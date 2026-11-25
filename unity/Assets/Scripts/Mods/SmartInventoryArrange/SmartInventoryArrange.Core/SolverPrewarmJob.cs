using System;
using System.Threading;

namespace SmartInventoryArrange.Core;

internal sealed class SolverPrewarmJob
{
	private readonly CancellationToken _lifetime;

	private readonly bool _makeRoom;

	internal SolverPrewarmJob(CancellationToken lifetime, bool makeRoom)
	{
		_lifetime = lifetime;
		_makeRoom = makeRoom;
	}

	internal void Run(CancellationToken hostToken)
	{
		using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(_lifetime, hostToken);
		CancellationToken token = cancellationTokenSource.Token;
		if (token.IsCancellationRequested)
		{
			return;
		}
		try
		{
			if (_makeRoom)
			{
				InsertStartupPrewarm.Run(token);
			}
		}
		catch (OperationCanceledException) when (token.IsCancellationRequested)
		{
			return;
		}
		catch (Exception)
		{
		}
		if (!token.IsCancellationRequested)
		{
			StartupPrewarm.Run(token);
		}
	}
}
