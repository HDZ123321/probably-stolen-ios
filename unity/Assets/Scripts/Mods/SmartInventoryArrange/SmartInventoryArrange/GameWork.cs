using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SmartInventoryArrange;

internal static class GameWork
{
	private sealed class OwnedRoutine : IEnumerator, IDisposable
	{
		private IEnumerator? _routine;

		private readonly Action? _unstarted;

		private readonly CancellationTokenSource _stop = CancellationTokenSource.CreateLinkedTokenSource(new CancellationToken[1] { _generation.Token });

		private int _lastAdvance = Time.frameCount;

		private bool _entered;

		private bool _expectsFrame = true;

		internal CancellationToken Token => _stop.Token;

		internal bool MissedFrameProgress
		{
			get
			{
				if (_expectsFrame)
				{
					return Time.frameCount - _lastAdvance > 8;
				}
				return false;
			}
		}

		public object Current => _routine?.Current;

		internal OwnedRoutine(IEnumerator routine, Action? unstarted)
		{
			_routine = routine;
			_unstarted = unstarted;
		}

		public void Reset()
		{
			throw new NotSupportedException();
		}

		public bool MoveNext()
		{
			if (_routine == null)
			{
				return false;
			}
			OwnedRoutine advancing = _advancing;
			_advancing = this;
			_entered = true;
			_lastAdvance = Time.frameCount;
			try
			{
				if (_routine.MoveNext())
				{
					object current = _routine.Current;
					bool expectsFrame = ((current == null || (current is int && (int)current == 0)) ? true : false);
					_expectsFrame = expectsFrame;
					return true;
				}
			}
			catch
			{
				Dispose();
				throw;
			}
			finally
			{
				_advancing = advancing;
			}
			Dispose();
			return false;
		}

		public void Dispose()
		{
			IEnumerator routine = _routine;
			if (routine == null)
			{
				return;
			}
			_routine = null;
			Coroutines.Remove(this);
			try
			{
				_stop.Cancel();
			}
			finally
			{
				_stop.Dispose();
				if (!_entered)
				{
					_unstarted?.Invoke();
				}
				(routine as IDisposable)?.Dispose();
			}
		}
	}

	private static CancellationTokenSource _generation = new CancellationTokenSource();

	private static readonly HashSet<OwnedRoutine> Coroutines = new HashSet<OwnedRoutine>();

	private static OwnedRoutine? _advancing;

	private const int MissedFrames = 8;

	internal static Task<T> Run<T>(Func<CancellationToken, T> work)
	{
		if (!StartupCompatibility.Available(CompatFeature.Scheduling))
		{
			return Task.FromException<T>(new InvalidOperationException("Required game scheduler API is unavailable; see SIA_COMPAT_DISABLED."));
		}
		return RunHosted(work);
	}

	private static Task<T> RunHosted<T>(Func<CancellationToken, T> work)
	{
		CancellationToken token = _advancing?.Token ?? _generation.Token;
		TaskCompletionSource<T> completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
		int state = 0;
		CancellationTokenRegistration registration = token.Register(CancelQueued);
		try
		{
			if (!ModHelper.RunInBackground("smart_inventory_arrange", (Action<CancellationToken>)delegate(CancellationToken hostToken)
			{
				if (Interlocked.CompareExchange(ref state, 1, 0) != 0)
				{
					return;
				}
				try
				{
					using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(token, hostToken);
					cancellationTokenSource.Token.ThrowIfCancellationRequested();
					T result = work(cancellationTokenSource.Token);
					cancellationTokenSource.Token.ThrowIfCancellationRequested();
					completion.TrySetResult(result);
				}
				catch (OperationCanceledException)
				{
					completion.TrySetCanceled();
				}
				catch (Exception exception2)
				{
					completion.TrySetException(exception2);
				}
				finally
				{
					registration.Dispose();
				}
			}, (Action)null))
			{
				CancelQueued();
				registration.Dispose();
			}
		}
		catch (Exception exception)
		{
			if (Interlocked.CompareExchange(ref state, 2, 0) == 0)
			{
				completion.TrySetException(exception);
			}
			registration.Dispose();
		}
		return completion.Task;
		void CancelQueued()
		{
			if (Interlocked.CompareExchange(ref state, 2, 0) == 0)
			{
				completion.TrySetCanceled();
			}
		}
	}

	internal static void CancelPendingAndRunning()
	{
		CancellationTokenSource generation = _generation;
		_generation = new CancellationTokenSource();
		generation.Cancel();
	}

	internal static void StartCoroutine(IEnumerator routine, Action? unstarted = null)
	{
		if (!StartupCompatibility.Available(CompatFeature.Scheduling))
		{
			throw new InvalidOperationException("Required game scheduler API is unavailable; see SIA_COMPAT_DISABLED.");
		}
		StartHosted(routine, unstarted);
	}

	private static void StartHosted(IEnumerator routine, Action? unstarted)
	{
		OwnedRoutine ownedRoutine = new OwnedRoutine(routine, unstarted);
		Coroutines.Add(ownedRoutine);
		try
		{
			if (ModHelper.StartCoroutine("smart_inventory_arrange", (IEnumerator)ownedRoutine) == null)
			{
				throw new OperationCanceledException("The game did not start this mod coroutine.");
			}
		}
		catch
		{
			ownedRoutine.Dispose();
			throw;
		}
	}

	internal static void DisposeCoroutines()
	{
		OwnedRoutine[] array = Coroutines.ToArray();
		foreach (OwnedRoutine ownedRoutine in array)
		{
			try
			{
				ownedRoutine.Dispose();
			}
			catch (Exception ex)
			{
				MonoLog.Warning("Coroutine cleanup: " + ex.Message);
			}
		}
	}

	internal static void ReapStopped()
	{
		if (!Application.isFocused)
		{
			return;
		}
		while (true)
		{
			OwnedRoutine ownedRoutine = null;
			foreach (OwnedRoutine coroutine in Coroutines)
			{
				if (coroutine.MissedFrameProgress)
				{
					ownedRoutine = coroutine;
					break;
				}
			}
			if (ownedRoutine == null)
			{
				break;
			}
			InputRecovery.PatchFault("owned-coroutine-stopped", new OperationCanceledException("The game's coroutine stopped advancing; releasing this mod's operation."));
			try
			{
				ownedRoutine.Dispose();
			}
			catch (Exception error)
			{
				InputRecovery.PatchFault("owned-coroutine-dispose", error);
			}
		}
	}
}
