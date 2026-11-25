using System;
using System.Collections.Generic;
using System.Reflection;

namespace AppraisalAssistant;

internal static class ValueReader
{
	private static readonly FieldInfo RegistryField = typeof(AppraisalItemRegistry).GetField("types", BindingFlags.Static | BindingFlags.NonPublic);

	internal static bool TryRead(GameItem item, out int value, out string reason)
	{
		string nativeDetailsId;
		return TryReadWithDetails(item, out value, out reason, out nativeDetailsId);
	}

	internal static bool TryReadWithDetails(GameItem item, out int value, out string reason, out string nativeDetailsId)
	{
		//IL_00d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Expected O, but got Unknown
		value = 0;
		nativeDetailsId = null;
		reason = "not applicable";
		string text = "common contract";
		try
		{
			if (item == null)
			{
				reason = "item not ready";
				return false;
			}
			if (!PriceCompatibility.CommonVerified() || RegistryField == null || !RegistryField.IsStatic || RegistryField.FieldType != typeof(List<AppraisalItemType>))
			{
				reason = "unverified appraisal registration; stage=" + text;
				return false;
			}
			if (item.modifiedState == null || item.modifiedState.dict == null)
			{
				reason = "item not ready";
				return false;
			}
			if (!item.IsTag("APPRAISAL_ITEM"))
			{
				return false;
			}
			List<AppraisalItemType> list = RegistryField.GetValue(null) as List<AppraisalItemType>;
			if (!SnapshotSafety.Verified())
			{
				reason = "unverified snapshot construction";
				return false;
			}
			TagSystem val = new TagSystem();
			foreach (KeyValuePair<string, TagState> item2 in item.modifiedState.dict)
			{
				if (item2.Value == null)
				{
					reason = "invalid tag entry";
					return false;
				}
				val.dict.Add(item2.Key, item2.Value.Clone());
			}
			PriceSnapshot priceSnapshot = new PriceSnapshot(val);
			Func<GameItem, int> func = null;
			RegisteredPriceReader registeredPriceReader = new RegisteredPriceReader(priceSnapshot, item);
			if (list == null)
			{
				if (((GameItem)priceSnapshot).IsTag("HAND_TAG"))
				{
					func = AppHandHelper.GetCorrectValue;
				}
				else if (((GameItem)priceSnapshot).IsTag("RIBWICH_TAG"))
				{
					func = RibwichHelper.GetCorrectValue;
				}
				else if (((GameItem)priceSnapshot).IsTag("PLASMA_CELL_TAG"))
				{
					func = PlasmaHelper.GetCorrectValue;
				}
			}
			else
			{
				FieldInfo fieldInfo = null;
				foreach (AppraisalItemType item3 in list)
				{
					if (item3 == null)
					{
						reason = "unverified appraisal registration";
						return false;
					}
					text = "type match " + item3.id;
					if (item3.isType == null && fieldInfo == null)
					{
						MethodInfo? getMethod = typeof(GameItem).GetProperty("identifier").GetGetMethod();
						SemanticMethod.Describe(getMethod, out var _, out var instructions);
						fieldInfo = PriceSnapshot.ScalarField(getMethod, instructions);
					}
					if ((item3.isType == null) ? ((string)fieldInfo.GetValue(item) == item3.itemId) : (NativePredicate(item3.isType) ? item3.isType((GameItem)(object)priceSnapshot) : Convert.ToBoolean(registeredPriceReader.Read(item3.isType))))
					{
						func = item3.getCorrectValue;
						break;
					}
				}
			}
			if (func == null)
			{
				reason = "unsupported appraisal type";
				return false;
			}
			if (func.GetInvocationList().Length != 1)
			{
				reason = "unverified appraisal registration";
				return false;
			}
			text = "price " + SemanticMethod.Signature(func.Method);
			int num = ((func.Method.Module.Assembly == typeof(GameItem).Assembly && PriceCompatibility.PriceVerified(func.Method)) ? func((GameItem)(object)priceSnapshot) : Convert.ToInt32(registeredPriceReader.Read(func)));
			if (num <= 0)
			{
				reason = "native value unavailable";
				return false;
			}
			value = num;
			if (func == new Func<GameItem, int>(AppHandHelper.GetCorrectValue))
			{
				nativeDetailsId = "hand";
			}
			else if (func == new Func<GameItem, int>(RibwichHelper.GetCorrectValue))
			{
				nativeDetailsId = "ribwich";
			}
			else if (func == new Func<GameItem, int>(PlasmaHelper.GetCorrectValue))
			{
				nativeDetailsId = "plasma_fuel";
			}
			reason = null;
			return true;
		}
		catch (NotSupportedException ex)
		{
			reason = "unverified appraisal registration; stage=" + text + "; " + ex.Message;
			return false;
		}
		catch (Exception ex2)
		{
			reason = "appraisal read failed: " + ex2.GetType().Name + "; stage=" + text + "; " + ex2.Message;
			return false;
		}
	}

	private static bool NativePredicate(Func<GameItem, bool> predicate)
	{
		if (predicate.GetInvocationList().Length != 1 || PriceCompatibility.HasPatches(predicate.Method))
		{
			return false;
		}
		if (!PriceCompatibility.PredicateVerified(predicate.Method, "HAND_TAG") && !PriceCompatibility.PredicateVerified(predicate.Method, "RIBWICH_TAG"))
		{
			return PriceCompatibility.PredicateVerified(predicate.Method, "PLASMA_CELL_TAG");
		}
		return true;
	}
}
