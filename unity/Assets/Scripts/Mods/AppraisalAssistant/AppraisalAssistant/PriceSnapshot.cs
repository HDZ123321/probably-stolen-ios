using System;
using System.Collections.Generic;
using System.Reflection;

namespace AppraisalAssistant;

internal sealed class PriceSnapshot : GameItem
{
	internal PriceSnapshot(TagSystem tags)
		: base((string)null, (PixelWindow)null)
	{
		((GameItem)this).state = tags;
		((GameItem)this).modifiedState = tags;
	}

	internal static FieldInfo ScalarField(MethodInfo getter, List<SemanticMethod.Instruction> instructions)
	{
		if (instructions.Count == 3 && instructions[0].Name == "ldarg.0" && instructions[1].Name == "ldfld" && instructions[2].Name == "ret" && instructions[1].Member is FieldInfo { IsStatic: false } fieldInfo && fieldInfo.FieldType == getter.ReturnType)
		{
			return fieldInfo;
		}
		throw new NotSupportedException("Item metadata layout changed: " + getter.Name);
	}

	public override void Destroy()
	{
		throw new NotSupportedException("Detached price input");
	}

	public override void Validate()
	{
		throw new NotSupportedException("Detached price input");
	}
}
