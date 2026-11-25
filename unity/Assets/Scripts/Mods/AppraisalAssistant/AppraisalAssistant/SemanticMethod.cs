using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace AppraisalAssistant;

internal static class SemanticMethod
{
	internal sealed class Instruction
	{
		internal string Name;

		internal MemberInfo Member;

		internal bool BackwardBranch;

		internal int Offset;

		internal object Operand;
	}

	private enum OperandKind
	{
		InlineBrTarget = 0,
		InlineField = 1,
		InlineI = 2,
		InlineI8 = 3,
		InlineMethod = 4,
		InlineNone = 5,
		InlinePhi = 6,
		InlineR = 7,
		InlineSig = 9,
		InlineString = 10,
		InlineSwitch = 11,
		InlineTok = 12,
		InlineType = 13,
		InlineVar = 14,
		ShortInlineBrTarget = 15,
		ShortInlineI = 16,
		ShortInlineR = 17,
		ShortInlineVar = 18
	}

	private readonly struct Code
	{
		internal readonly string Name;

		internal readonly OperandKind OperandType;

		internal Code(string name, OperandKind operand)
		{
			Name = name;
			OperandType = operand;
		}
	}

	private static readonly Dictionary<short, Code> Codes = MakeCodes();

	internal static string TypeName(Type type)
	{
		if (type.IsByRef)
		{
			return TypeName(type.GetElementType()) + "&";
		}
		if (type.IsPointer)
		{
			return TypeName(type.GetElementType()) + "*";
		}
		if (type.IsArray)
		{
			return TypeName(type.GetElementType()) + "[" + new string(',', type.GetArrayRank() - 1) + "]";
		}
		if (type.IsGenericParameter)
		{
			return ((type.DeclaringMethod == null) ? "!" : "!!") + type.GenericParameterPosition;
		}
		string text = type.Assembly.GetName().Name;
		switch (text)
		{
		default:
			if (!text.StartsWith("System.", StringComparison.Ordinal))
			{
				break;
			}
			goto case "mscorlib";
		case "mscorlib":
		case "netstandard":
		case "System":
			text = "bcl";
			break;
		}
		string fullName = (type.IsGenericType ? type.GetGenericTypeDefinition() : type).FullName;
		fullName = Regex.Replace(fullName, "<>c__DisplayClass[0-9]+_", "<>c__DisplayClass_");
		if (type.IsGenericType)
		{
			List<string> list = new List<string>();
			Type[] genericArguments = type.GetGenericArguments();
			foreach (Type type2 in genericArguments)
			{
				list.Add(TypeName(type2));
			}
			fullName = fullName + "<" + string.Join(",", list) + ">";
		}
		return text + ":" + fullName;
	}

	internal static string Signature(MethodBase method, bool named = true)
	{
		List<string> list = new List<string>();
		ParameterInfo[] parameters = method.GetParameters();
		foreach (ParameterInfo parameterInfo in parameters)
		{
			list.Add(TypeName(parameterInfo.ParameterType));
		}
		string text = "";
		if (method.IsGenericMethod)
		{
			Type[] genericArguments = method.GetGenericArguments();
			foreach (Type type in genericArguments)
			{
				text = text + "<" + TypeName(type) + ">";
			}
		}
		return (named ? (TypeName(method.DeclaringType) + "::" + method.Name) : "predicate") + text + "|" + method.IsStatic + "|" + (int)method.CallingConvention + "|" + method.IsVirtual + "|" + method.IsFinal + "(" + string.Join(",", list) + ")->" + ((method is MethodInfo methodInfo) ? TypeName(methodInfo.ReturnType) : "ctor");
	}

	private static string MemberName(MemberInfo member)
	{
		if (member is Type type)
		{
			return TypeName(type);
		}
		if (member is MethodBase method)
		{
			return Signature(method);
		}
		if (member is FieldInfo fieldInfo)
		{
			return TypeName(fieldInfo.DeclaringType) + "::" + fieldInfo.Name + ":" + TypeName(fieldInfo.FieldType) + "|" + fieldInfo.IsStatic;
		}
		throw new NotSupportedException("Unsupported metadata member");
	}

	internal static string Fingerprint(MethodBase method, out List<MethodBase> dependencies, bool named = true)
	{
		List<Instruction> instructions;
		return Describe(method, out dependencies, out instructions, named);
	}

	internal static string Describe(MethodBase method, out List<MethodBase> dependencies, out List<Instruction> instructions, bool named = true)
	{
		instructions = new List<Instruction>();
		dependencies = new List<MethodBase>();
		if (method.IsStatic && method.Name != ".cctor" && method.DeclaringType.TypeInitializer != null)
		{
			dependencies.Add(method.DeclaringType.TypeInitializer);
		}
		MethodBody methodBody = method.GetMethodBody();
		if (methodBody == null)
		{
			throw new NotSupportedException("No managed method body");
		}
		StringBuilder stringBuilder = new StringBuilder(Signature(method, named));
		stringBuilder.Append('|').Append(methodBody.InitLocals).Append('|')
			.Append(methodBody.MaxStackSize);
		foreach (LocalVariableInfo localVariable in methodBody.LocalVariables)
		{
			stringBuilder.Append("|local:").Append(TypeName(localVariable.LocalType)).Append(':')
				.Append(localVariable.IsPinned);
		}
		byte[] iLAsByteArray = methodBody.GetILAsByteArray();
		int num2;
		for (int i = 0; i < iLAsByteArray.Length; i = checked(i + num2))
		{
			int offset = i;
			short num = iLAsByteArray[i++];
			if (num == 254)
			{
				num = (short)(0xFE00 | iLAsByteArray[i++]);
			}
			Code code = Codes[num];
			Instruction instruction = new Instruction
			{
				Name = code.Name,
				Offset = offset
			};
			string text;
			switch (code.OperandType)
			{
			case OperandKind.InlineNone:
				text = "";
				num2 = 0;
				break;
			case OperandKind.ShortInlineBrTarget:
			case OperandKind.ShortInlineI:
			case OperandKind.ShortInlineVar:
				text = iLAsByteArray[i].ToString(CultureInfo.InvariantCulture);
				num2 = 1;
				break;
			case OperandKind.InlineVar:
				text = BitConverter.ToUInt16(iLAsByteArray, i).ToString(CultureInfo.InvariantCulture);
				num2 = 2;
				break;
			case OperandKind.InlineBrTarget:
			case OperandKind.InlineI:
				text = BitConverter.ToInt32(iLAsByteArray, i).ToString(CultureInfo.InvariantCulture);
				num2 = 4;
				break;
			case OperandKind.InlineI8:
				text = BitConverter.ToInt64(iLAsByteArray, i).ToString(CultureInfo.InvariantCulture);
				num2 = 8;
				break;
			case OperandKind.ShortInlineR:
				text = Convert.ToBase64String(iLAsByteArray, i, 4);
				num2 = 4;
				break;
			case OperandKind.InlineR:
				text = Convert.ToBase64String(iLAsByteArray, i, 8);
				num2 = 8;
				break;
			case OperandKind.InlineSwitch:
				num2 = checked(4 + 4 * BitConverter.ToInt32(iLAsByteArray, i));
				text = Convert.ToBase64String(iLAsByteArray, i, num2);
				break;
			case OperandKind.InlineString:
				text = method.Module.ResolveString(BitConverter.ToInt32(iLAsByteArray, i));
				num2 = 4;
				break;
			case OperandKind.InlineField:
			case OperandKind.InlineMethod:
			case OperandKind.InlineTok:
			case OperandKind.InlineType:
			{
				MemberInfo memberInfo = method.Module.ResolveMember(BitConverter.ToInt32(iLAsByteArray, i), method.DeclaringType.GetGenericArguments(), method.IsGenericMethod ? method.GetGenericArguments() : null);
				text = MemberName(memberInfo);
				num2 = 4;
				instruction.Member = memberInfo;
				if (memberInfo is MethodBase item)
				{
					dependencies.Add(item);
				}
				if (memberInfo is FieldInfo { IsStatic: not false } fieldInfo && fieldInfo.DeclaringType.TypeInitializer != null && fieldInfo.DeclaringType.TypeInitializer != method)
				{
					dependencies.Add(fieldInfo.DeclaringType.TypeInitializer);
				}
				break;
			}
			default:
				throw new NotSupportedException("Unsupported method operand: " + code.OperandType);
			}
			if (code.OperandType == OperandKind.ShortInlineBrTarget)
			{
				instruction.BackwardBranch = (sbyte)iLAsByteArray[i] < 0;
			}
			if (code.OperandType == OperandKind.InlineBrTarget)
			{
				instruction.BackwardBranch = BitConverter.ToInt32(iLAsByteArray, i) < 0;
			}
			if (code.OperandType == OperandKind.InlineSwitch)
			{
				for (int j = 0; j < BitConverter.ToInt32(iLAsByteArray, i); j++)
				{
					instruction.BackwardBranch |= BitConverter.ToInt32(iLAsByteArray, i + 4 + j * 4) < 0;
				}
			}
			switch (code.OperandType)
			{
			case OperandKind.ShortInlineBrTarget:
				instruction.Operand = i + num2 + (sbyte)iLAsByteArray[i];
				break;
			case OperandKind.InlineBrTarget:
				instruction.Operand = i + num2 + BitConverter.ToInt32(iLAsByteArray, i);
				break;
			case OperandKind.ShortInlineI:
				instruction.Operand = (int)(sbyte)iLAsByteArray[i];
				break;
			case OperandKind.ShortInlineVar:
				instruction.Operand = (int)iLAsByteArray[i];
				break;
			case OperandKind.InlineVar:
				instruction.Operand = (int)BitConverter.ToUInt16(iLAsByteArray, i);
				break;
			case OperandKind.InlineI:
				instruction.Operand = BitConverter.ToInt32(iLAsByteArray, i);
				break;
			case OperandKind.InlineI8:
				instruction.Operand = BitConverter.ToInt64(iLAsByteArray, i);
				break;
			case OperandKind.ShortInlineR:
				instruction.Operand = BitConverter.ToSingle(iLAsByteArray, i);
				break;
			case OperandKind.InlineR:
				instruction.Operand = BitConverter.ToDouble(iLAsByteArray, i);
				break;
			case OperandKind.InlineString:
				instruction.Operand = text;
				break;
			case OperandKind.InlineSwitch:
			{
				int[] array = new int[BitConverter.ToInt32(iLAsByteArray, i)];
				for (int k = 0; k < array.Length; k++)
				{
					array[k] = i + num2 + BitConverter.ToInt32(iLAsByteArray, i + 4 + k * 4);
				}
				instruction.Operand = array;
				break;
			}
			}
			instructions.Add(instruction);
			stringBuilder.Append('|').Append(code.Name.Length).Append(':')
				.Append(code.Name)
				.Append(':')
				.Append(text.Length)
				.Append(':')
				.Append(text);
		}
		foreach (ExceptionHandlingClause exceptionHandlingClause in methodBody.ExceptionHandlingClauses)
		{
			stringBuilder.Append("|eh:").Append((int)exceptionHandlingClause.Flags).Append(':')
				.Append(exceptionHandlingClause.TryOffset)
				.Append(':')
				.Append(exceptionHandlingClause.TryLength)
				.Append(':')
				.Append(exceptionHandlingClause.HandlerOffset)
				.Append(':')
				.Append(exceptionHandlingClause.HandlerLength);
			if (exceptionHandlingClause.Flags == ExceptionHandlingClauseOptions.Clause)
			{
				stringBuilder.Append(':').Append((exceptionHandlingClause.CatchType == null) ? "" : TypeName(exceptionHandlingClause.CatchType));
			}
			if (exceptionHandlingClause.Flags == ExceptionHandlingClauseOptions.Filter)
			{
				stringBuilder.Append(':').Append(exceptionHandlingClause.FilterOffset);
			}
		}
		using SHA256 sHA = SHA256.Create();
		return Convert.ToBase64String(sHA.ComputeHash(Encoding.UTF8.GetBytes(stringBuilder.ToString())));
	}

	private static Dictionary<short, Code> MakeCodes()
	{
		return new Dictionary<short, Code>
		{
			[-512] = new Code("arglist", OperandKind.InlineNone),
			[-511] = new Code("ceq", OperandKind.InlineNone),
			[-510] = new Code("cgt", OperandKind.InlineNone),
			[-509] = new Code("cgt.un", OperandKind.InlineNone),
			[-508] = new Code("clt", OperandKind.InlineNone),
			[-507] = new Code("clt.un", OperandKind.InlineNone),
			[-506] = new Code("ldftn", OperandKind.InlineMethod),
			[-505] = new Code("ldvirtftn", OperandKind.InlineMethod),
			[-503] = new Code("ldarg", OperandKind.InlineVar),
			[-502] = new Code("ldarga", OperandKind.InlineVar),
			[-501] = new Code("starg", OperandKind.InlineVar),
			[-500] = new Code("ldloc", OperandKind.InlineVar),
			[-499] = new Code("ldloca", OperandKind.InlineVar),
			[-498] = new Code("stloc", OperandKind.InlineVar),
			[-497] = new Code("localloc", OperandKind.InlineNone),
			[-495] = new Code("endfilter", OperandKind.InlineNone),
			[-494] = new Code("unaligned.", OperandKind.ShortInlineI),
			[-493] = new Code("volatile.", OperandKind.InlineNone),
			[-492] = new Code("tail.", OperandKind.InlineNone),
			[-491] = new Code("initobj", OperandKind.InlineType),
			[-490] = new Code("constrained.", OperandKind.InlineType),
			[-489] = new Code("cpblk", OperandKind.InlineNone),
			[-488] = new Code("initblk", OperandKind.InlineNone),
			[-486] = new Code("rethrow", OperandKind.InlineNone),
			[-484] = new Code("sizeof", OperandKind.InlineType),
			[-483] = new Code("refanytype", OperandKind.InlineNone),
			[-482] = new Code("readonly.", OperandKind.InlineNone),
			[0] = new Code("nop", OperandKind.InlineNone),
			[1] = new Code("break", OperandKind.InlineNone),
			[2] = new Code("ldarg.0", OperandKind.InlineNone),
			[3] = new Code("ldarg.1", OperandKind.InlineNone),
			[4] = new Code("ldarg.2", OperandKind.InlineNone),
			[5] = new Code("ldarg.3", OperandKind.InlineNone),
			[6] = new Code("ldloc.0", OperandKind.InlineNone),
			[7] = new Code("ldloc.1", OperandKind.InlineNone),
			[8] = new Code("ldloc.2", OperandKind.InlineNone),
			[9] = new Code("ldloc.3", OperandKind.InlineNone),
			[10] = new Code("stloc.0", OperandKind.InlineNone),
			[11] = new Code("stloc.1", OperandKind.InlineNone),
			[12] = new Code("stloc.2", OperandKind.InlineNone),
			[13] = new Code("stloc.3", OperandKind.InlineNone),
			[14] = new Code("ldarg.s", OperandKind.ShortInlineVar),
			[15] = new Code("ldarga.s", OperandKind.ShortInlineVar),
			[16] = new Code("starg.s", OperandKind.ShortInlineVar),
			[17] = new Code("ldloc.s", OperandKind.ShortInlineVar),
			[18] = new Code("ldloca.s", OperandKind.ShortInlineVar),
			[19] = new Code("stloc.s", OperandKind.ShortInlineVar),
			[20] = new Code("ldnull", OperandKind.InlineNone),
			[21] = new Code("ldc.i4.m1", OperandKind.InlineNone),
			[22] = new Code("ldc.i4.0", OperandKind.InlineNone),
			[23] = new Code("ldc.i4.1", OperandKind.InlineNone),
			[24] = new Code("ldc.i4.2", OperandKind.InlineNone),
			[25] = new Code("ldc.i4.3", OperandKind.InlineNone),
			[26] = new Code("ldc.i4.4", OperandKind.InlineNone),
			[27] = new Code("ldc.i4.5", OperandKind.InlineNone),
			[28] = new Code("ldc.i4.6", OperandKind.InlineNone),
			[29] = new Code("ldc.i4.7", OperandKind.InlineNone),
			[30] = new Code("ldc.i4.8", OperandKind.InlineNone),
			[31] = new Code("ldc.i4.s", OperandKind.ShortInlineI),
			[32] = new Code("ldc.i4", OperandKind.InlineI),
			[33] = new Code("ldc.i8", OperandKind.InlineI8),
			[34] = new Code("ldc.r4", OperandKind.ShortInlineR),
			[35] = new Code("ldc.r8", OperandKind.InlineR),
			[37] = new Code("dup", OperandKind.InlineNone),
			[38] = new Code("pop", OperandKind.InlineNone),
			[39] = new Code("jmp", OperandKind.InlineMethod),
			[40] = new Code("call", OperandKind.InlineMethod),
			[41] = new Code("calli", OperandKind.InlineSig),
			[42] = new Code("ret", OperandKind.InlineNone),
			[43] = new Code("br.s", OperandKind.ShortInlineBrTarget),
			[44] = new Code("brfalse.s", OperandKind.ShortInlineBrTarget),
			[45] = new Code("brtrue.s", OperandKind.ShortInlineBrTarget),
			[46] = new Code("beq.s", OperandKind.ShortInlineBrTarget),
			[47] = new Code("bge.s", OperandKind.ShortInlineBrTarget),
			[48] = new Code("bgt.s", OperandKind.ShortInlineBrTarget),
			[49] = new Code("ble.s", OperandKind.ShortInlineBrTarget),
			[50] = new Code("blt.s", OperandKind.ShortInlineBrTarget),
			[51] = new Code("bne.un.s", OperandKind.ShortInlineBrTarget),
			[52] = new Code("bge.un.s", OperandKind.ShortInlineBrTarget),
			[53] = new Code("bgt.un.s", OperandKind.ShortInlineBrTarget),
			[54] = new Code("ble.un.s", OperandKind.ShortInlineBrTarget),
			[55] = new Code("blt.un.s", OperandKind.ShortInlineBrTarget),
			[56] = new Code("br", OperandKind.InlineBrTarget),
			[57] = new Code("brfalse", OperandKind.InlineBrTarget),
			[58] = new Code("brtrue", OperandKind.InlineBrTarget),
			[59] = new Code("beq", OperandKind.InlineBrTarget),
			[60] = new Code("bge", OperandKind.InlineBrTarget),
			[61] = new Code("bgt", OperandKind.InlineBrTarget),
			[62] = new Code("ble", OperandKind.InlineBrTarget),
			[63] = new Code("blt", OperandKind.InlineBrTarget),
			[64] = new Code("bne.un", OperandKind.InlineBrTarget),
			[65] = new Code("bge.un", OperandKind.InlineBrTarget),
			[66] = new Code("bgt.un", OperandKind.InlineBrTarget),
			[67] = new Code("ble.un", OperandKind.InlineBrTarget),
			[68] = new Code("blt.un", OperandKind.InlineBrTarget),
			[69] = new Code("switch", OperandKind.InlineSwitch),
			[70] = new Code("ldind.i1", OperandKind.InlineNone),
			[71] = new Code("ldind.u1", OperandKind.InlineNone),
			[72] = new Code("ldind.i2", OperandKind.InlineNone),
			[73] = new Code("ldind.u2", OperandKind.InlineNone),
			[74] = new Code("ldind.i4", OperandKind.InlineNone),
			[75] = new Code("ldind.u4", OperandKind.InlineNone),
			[76] = new Code("ldind.i8", OperandKind.InlineNone),
			[77] = new Code("ldind.i", OperandKind.InlineNone),
			[78] = new Code("ldind.r4", OperandKind.InlineNone),
			[79] = new Code("ldind.r8", OperandKind.InlineNone),
			[80] = new Code("ldind.ref", OperandKind.InlineNone),
			[81] = new Code("stind.ref", OperandKind.InlineNone),
			[82] = new Code("stind.i1", OperandKind.InlineNone),
			[83] = new Code("stind.i2", OperandKind.InlineNone),
			[84] = new Code("stind.i4", OperandKind.InlineNone),
			[85] = new Code("stind.i8", OperandKind.InlineNone),
			[86] = new Code("stind.r4", OperandKind.InlineNone),
			[87] = new Code("stind.r8", OperandKind.InlineNone),
			[88] = new Code("add", OperandKind.InlineNone),
			[89] = new Code("sub", OperandKind.InlineNone),
			[90] = new Code("mul", OperandKind.InlineNone),
			[91] = new Code("div", OperandKind.InlineNone),
			[92] = new Code("div.un", OperandKind.InlineNone),
			[93] = new Code("rem", OperandKind.InlineNone),
			[94] = new Code("rem.un", OperandKind.InlineNone),
			[95] = new Code("and", OperandKind.InlineNone),
			[96] = new Code("or", OperandKind.InlineNone),
			[97] = new Code("xor", OperandKind.InlineNone),
			[98] = new Code("shl", OperandKind.InlineNone),
			[99] = new Code("shr", OperandKind.InlineNone),
			[100] = new Code("shr.un", OperandKind.InlineNone),
			[101] = new Code("neg", OperandKind.InlineNone),
			[102] = new Code("not", OperandKind.InlineNone),
			[103] = new Code("conv.i1", OperandKind.InlineNone),
			[104] = new Code("conv.i2", OperandKind.InlineNone),
			[105] = new Code("conv.i4", OperandKind.InlineNone),
			[106] = new Code("conv.i8", OperandKind.InlineNone),
			[107] = new Code("conv.r4", OperandKind.InlineNone),
			[108] = new Code("conv.r8", OperandKind.InlineNone),
			[109] = new Code("conv.u4", OperandKind.InlineNone),
			[110] = new Code("conv.u8", OperandKind.InlineNone),
			[111] = new Code("callvirt", OperandKind.InlineMethod),
			[112] = new Code("cpobj", OperandKind.InlineType),
			[113] = new Code("ldobj", OperandKind.InlineType),
			[114] = new Code("ldstr", OperandKind.InlineString),
			[115] = new Code("newobj", OperandKind.InlineMethod),
			[116] = new Code("castclass", OperandKind.InlineType),
			[117] = new Code("isinst", OperandKind.InlineType),
			[118] = new Code("conv.r.un", OperandKind.InlineNone),
			[121] = new Code("unbox", OperandKind.InlineType),
			[122] = new Code("throw", OperandKind.InlineNone),
			[123] = new Code("ldfld", OperandKind.InlineField),
			[124] = new Code("ldflda", OperandKind.InlineField),
			[125] = new Code("stfld", OperandKind.InlineField),
			[126] = new Code("ldsfld", OperandKind.InlineField),
			[127] = new Code("ldsflda", OperandKind.InlineField),
			[128] = new Code("stsfld", OperandKind.InlineField),
			[129] = new Code("stobj", OperandKind.InlineType),
			[130] = new Code("conv.ovf.i1.un", OperandKind.InlineNone),
			[131] = new Code("conv.ovf.i2.un", OperandKind.InlineNone),
			[132] = new Code("conv.ovf.i4.un", OperandKind.InlineNone),
			[133] = new Code("conv.ovf.i8.un", OperandKind.InlineNone),
			[134] = new Code("conv.ovf.u1.un", OperandKind.InlineNone),
			[135] = new Code("conv.ovf.u2.un", OperandKind.InlineNone),
			[136] = new Code("conv.ovf.u4.un", OperandKind.InlineNone),
			[137] = new Code("conv.ovf.u8.un", OperandKind.InlineNone),
			[138] = new Code("conv.ovf.i.un", OperandKind.InlineNone),
			[139] = new Code("conv.ovf.u.un", OperandKind.InlineNone),
			[140] = new Code("box", OperandKind.InlineType),
			[141] = new Code("newarr", OperandKind.InlineType),
			[142] = new Code("ldlen", OperandKind.InlineNone),
			[143] = new Code("ldelema", OperandKind.InlineType),
			[144] = new Code("ldelem.i1", OperandKind.InlineNone),
			[145] = new Code("ldelem.u1", OperandKind.InlineNone),
			[146] = new Code("ldelem.i2", OperandKind.InlineNone),
			[147] = new Code("ldelem.u2", OperandKind.InlineNone),
			[148] = new Code("ldelem.i4", OperandKind.InlineNone),
			[149] = new Code("ldelem.u4", OperandKind.InlineNone),
			[150] = new Code("ldelem.i8", OperandKind.InlineNone),
			[151] = new Code("ldelem.i", OperandKind.InlineNone),
			[152] = new Code("ldelem.r4", OperandKind.InlineNone),
			[153] = new Code("ldelem.r8", OperandKind.InlineNone),
			[154] = new Code("ldelem.ref", OperandKind.InlineNone),
			[155] = new Code("stelem.i", OperandKind.InlineNone),
			[156] = new Code("stelem.i1", OperandKind.InlineNone),
			[157] = new Code("stelem.i2", OperandKind.InlineNone),
			[158] = new Code("stelem.i4", OperandKind.InlineNone),
			[159] = new Code("stelem.i8", OperandKind.InlineNone),
			[160] = new Code("stelem.r4", OperandKind.InlineNone),
			[161] = new Code("stelem.r8", OperandKind.InlineNone),
			[162] = new Code("stelem.ref", OperandKind.InlineNone),
			[163] = new Code("ldelem", OperandKind.InlineType),
			[164] = new Code("stelem", OperandKind.InlineType),
			[165] = new Code("unbox.any", OperandKind.InlineType),
			[179] = new Code("conv.ovf.i1", OperandKind.InlineNone),
			[180] = new Code("conv.ovf.u1", OperandKind.InlineNone),
			[181] = new Code("conv.ovf.i2", OperandKind.InlineNone),
			[182] = new Code("conv.ovf.u2", OperandKind.InlineNone),
			[183] = new Code("conv.ovf.i4", OperandKind.InlineNone),
			[184] = new Code("conv.ovf.u4", OperandKind.InlineNone),
			[185] = new Code("conv.ovf.i8", OperandKind.InlineNone),
			[186] = new Code("conv.ovf.u8", OperandKind.InlineNone),
			[194] = new Code("refanyval", OperandKind.InlineType),
			[195] = new Code("ckfinite", OperandKind.InlineNone),
			[198] = new Code("mkrefany", OperandKind.InlineType),
			[208] = new Code("ldtoken", OperandKind.InlineTok),
			[209] = new Code("conv.u2", OperandKind.InlineNone),
			[210] = new Code("conv.u1", OperandKind.InlineNone),
			[211] = new Code("conv.i", OperandKind.InlineNone),
			[212] = new Code("conv.ovf.i", OperandKind.InlineNone),
			[213] = new Code("conv.ovf.u", OperandKind.InlineNone),
			[214] = new Code("add.ovf", OperandKind.InlineNone),
			[215] = new Code("add.ovf.un", OperandKind.InlineNone),
			[216] = new Code("mul.ovf", OperandKind.InlineNone),
			[217] = new Code("mul.ovf.un", OperandKind.InlineNone),
			[218] = new Code("sub.ovf", OperandKind.InlineNone),
			[219] = new Code("sub.ovf.un", OperandKind.InlineNone),
			[220] = new Code("endfinally", OperandKind.InlineNone),
			[221] = new Code("leave", OperandKind.InlineBrTarget),
			[222] = new Code("leave.s", OperandKind.ShortInlineBrTarget),
			[223] = new Code("stind.i", OperandKind.InlineNone),
			[224] = new Code("conv.u", OperandKind.InlineNone),
			[248] = new Code("prefix7", OperandKind.InlineNone),
			[249] = new Code("prefix6", OperandKind.InlineNone),
			[250] = new Code("prefix5", OperandKind.InlineNone),
			[251] = new Code("prefix4", OperandKind.InlineNone),
			[252] = new Code("prefix3", OperandKind.InlineNone),
			[253] = new Code("prefix2", OperandKind.InlineNone),
			[254] = new Code("prefix1", OperandKind.InlineNone),
			[255] = new Code("prefixref", OperandKind.InlineNone)
		};
	}
}
