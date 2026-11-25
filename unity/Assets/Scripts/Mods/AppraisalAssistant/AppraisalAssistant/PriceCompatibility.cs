using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace AppraisalAssistant;

internal static class PriceCompatibility
{
	private static readonly Dictionary<string, string> Expected = MakeExpected();

	private static readonly Dictionary<MethodBase, bool> Checked = new Dictionary<MethodBase, bool>();

	private static readonly HashSet<string> ExternalCalls = MakeExternalCalls();

	private static readonly Dictionary<MethodBase, bool> SafeGraphs = new Dictionary<MethodBase, bool>();

	private static readonly Dictionary<MethodBase, bool> Graphs = new Dictionary<MethodBase, bool>();

	private static readonly Dictionary<MethodBase, string> Predicates = new Dictionary<MethodBase, string>();

	private static readonly Dictionary<MethodBase, List<MethodBase>> ReadDependencies = new Dictionary<MethodBase, List<MethodBase>>();

	private static readonly MethodBase[] Common = new MethodBase[4]
	{
		typeof(GameItem).GetMethod("IsTag", new Type[1] { typeof(string) }),
		typeof(GameItem).GetProperty("modifiedState").GetSetMethod(),
		typeof(TagSystem).GetConstructor(Type.EmptyTypes),
		typeof(TagState).GetMethod("Clone", Type.EmptyTypes)
	};

	private static readonly HashSet<string> ArithmeticOps = new HashSet<string>
	{
		"nop", "ldnull", "ldstr", "dup", "pop", "ret", "call", "callvirt", "newobj", "ldftn",
		"add", "add.ovf", "add.ovf.un", "sub", "sub.ovf", "sub.ovf.un", "mul", "mul.ovf", "mul.ovf.un", "div",
		"div.un", "rem", "rem.un", "and", "or", "xor", "not", "neg", "shl", "shr",
		"shr.un", "ceq", "cgt", "cgt.un", "clt", "clt.un", "br", "br.s", "brtrue", "brtrue.s",
		"brfalse", "brfalse.s", "beq", "beq.s", "bne.un", "bne.un.s", "bge", "bge.s", "bge.un", "bge.un.s",
		"bgt", "bgt.s", "bgt.un", "bgt.un.s", "ble", "ble.s", "ble.un", "ble.un.s", "blt", "blt.s",
		"blt.un", "blt.un.s", "switch"
	};

	internal static bool TagReadVerified()
	{
		return ExactGraphVerified(Common[0]);
	}

	internal static bool HasPatches(MethodBase method)
	{
		Patches patchInfo = Harmony.GetPatchInfo(method);
		if (patchInfo != null)
		{
			if (patchInfo.Prefixes.Count == 0 && patchInfo.Postfixes.Count == 0 && patchInfo.Transpilers.Count == 0)
			{
				return patchInfo.Finalizers.Count != 0;
			}
			return true;
		}
		return false;
	}

	internal static string PatchedMethod(MethodBase method)
	{
		Patches patchInfo = Harmony.GetPatchInfo(method);
		return SemanticMethod.Signature(method) + "; patch owners=" + ((patchInfo == null) ? "none" : string.Join(",", patchInfo.Owners));
	}

	internal static bool ReadMethodVerified(MethodBase method, out string reason)
	{
		reason = null;
		if (!ExactGraphVerified(method))
		{
			reason = "native contract: " + SemanticMethod.Signature(method);
			return false;
		}
		return UnpatchedGraph(method, new HashSet<MethodBase>(), out reason);
	}

	private static bool UnpatchedGraph(MethodBase method, HashSet<MethodBase> visited, out string reason)
	{
		reason = null;
		if (!visited.Add(method))
		{
			return true;
		}
		if (visited.Count > 512)
		{
			reason = "native read dependency limit";
			return false;
		}
		if (HasPatches(method))
		{
			reason = "patched dependency: " + PatchedMethod(method);
			return false;
		}
		if (method.Module.Assembly != typeof(GameItem).Assembly)
		{
			return true;
		}
		if (!ReadDependencies.TryGetValue(method, out var value))
		{
			SemanticMethod.Fingerprint(method, out value);
			ReadDependencies.Add(method, value);
		}
		foreach (MethodBase item in value)
		{
			if (!UnpatchedGraph(item, visited, out reason))
			{
				return false;
			}
		}
		return true;
	}

	internal static bool CommonVerified()
	{
		MethodBase[] common = Common;
		for (int i = 0; i < common.Length; i++)
		{
			if (!ExactGraphVerified(common[i]))
			{
				return false;
			}
		}
		return true;
	}

	internal static bool Verified(MethodBase method)
	{
		if (method == null)
		{
			return false;
		}
		if (Checked.TryGetValue(method, out var value))
		{
			return value;
		}
		try
		{
			string key = SemanticMethod.Signature(method);
			value = Expected.TryGetValue(key, out var value2) && SemanticMethod.Fingerprint(method, out var _) == value2;
		}
		catch
		{
			value = false;
		}
		Checked[method] = value;
		return value;
	}

	internal static bool PredicateVerified(MethodInfo method, string tag)
	{
		if (method == null || method.Module.Assembly != typeof(GameItem).Assembly)
		{
			return false;
		}
		try
		{
			if (!Predicates.TryGetValue(method, out var value))
			{
				value = (Predicates[method] = SemanticMethod.Fingerprint(method, out var _, named: false));
			}
			return value == PredicateHash(tag);
		}
		catch
		{
			return false;
		}
	}

	internal static bool PriceVerified(MethodBase method)
	{
		if (method == null)
		{
			return false;
		}
		if (SafeGraphs.TryGetValue(method, out var value))
		{
			return value;
		}
		value = VerifyGraph(method, new HashSet<MethodBase>(), allowFormula: true);
		SafeGraphs[method] = value;
		return value;
	}

	private static bool ExactGraphVerified(MethodBase method)
	{
		if (method == null)
		{
			return false;
		}
		if (Graphs.TryGetValue(method, out var value))
		{
			return value;
		}
		value = VerifyGraph(method, new HashSet<MethodBase>(), allowFormula: false);
		Graphs[method] = value;
		return value;
	}

	private static bool VerifyGraph(MethodBase method, HashSet<MethodBase> path, bool allowFormula)
	{
		if (!path.Add(method))
		{
			return false;
		}
		try
		{
			SemanticMethod.Describe(method, out var dependencies, out var instructions);
			if (!Verified(method) && (!allowFormula || !ArithmeticMethod(method, instructions)))
			{
				return false;
			}
			foreach (MethodBase item in dependencies)
			{
				if (item.Module.Assembly == typeof(GameItem).Assembly)
				{
					if (!VerifyGraph(item, path, allowFormula))
					{
						return false;
					}
				}
				else if (!ExternalCalls.Contains(SemanticMethod.Signature(item)) && !PureMath(item))
				{
					return false;
				}
			}
			return true;
		}
		catch
		{
			return false;
		}
		finally
		{
			path.Remove(method);
		}
	}

	private static bool PureMath(MethodBase method)
	{
		if (!method.IsStatic || method.DeclaringType != typeof(Math))
		{
			return false;
		}
		ParameterInfo[] parameters = method.GetParameters();
		foreach (ParameterInfo parameterInfo in parameters)
		{
			if (!parameterInfo.ParameterType.IsPrimitive || parameterInfo.ParameterType.IsByRef)
			{
				return false;
			}
		}
		if (method is MethodInfo methodInfo)
		{
			return methodInfo.ReturnType.IsPrimitive;
		}
		return false;
	}

	private static bool ArithmeticMethod(MethodBase method, List<SemanticMethod.Instruction> instructions)
	{
		if (!(method is MethodInfo methodInfo) || !method.IsStatic || method.IsVirtual || !methodInfo.ReturnType.IsPrimitive)
		{
			return false;
		}
		Type declaringType = method.DeclaringType;
		if (declaringType != typeof(AppHandHelper) && declaringType != typeof(RibwichHelper) && declaringType != typeof(PlasmaHelper))
		{
			return false;
		}
		ParameterInfo[] parameters = method.GetParameters();
		foreach (ParameterInfo parameterInfo in parameters)
		{
			if (parameterInfo.ParameterType.IsByRef || parameterInfo.ParameterType.IsPointer)
			{
				return false;
			}
		}
		if (method.GetMethodBody().ExceptionHandlingClauses.Count != 0)
		{
			return false;
		}
		foreach (SemanticMethod.Instruction instruction in instructions)
		{
			string name = instruction.Name;
			if (instruction.BackwardBranch)
			{
				return false;
			}
			if (!ArithmeticOps.Contains(name) && !name.StartsWith("ldc.", StringComparison.Ordinal) && !name.StartsWith("conv.", StringComparison.Ordinal) && !(name == "ldarg") && !(name == "ldarg.s") && !name.StartsWith("ldarg.", StringComparison.Ordinal) && !(name == "ldloc") && !(name == "ldloc.s") && !name.StartsWith("ldloc.", StringComparison.Ordinal) && !(name == "stloc") && !(name == "stloc.s") && !name.StartsWith("stloc.", StringComparison.Ordinal))
			{
				return false;
			}
		}
		return true;
	}

	private static Dictionary<string, string> MakeExpected()
	{
		return new Dictionary<string, string>
		{
			["Assembly-CSharp:AppraisalItemType::Matches|False|33|False|False(Assembly-CSharp:GameItem)->bcl:System.Boolean"] = "eGE4w4wNsbCxH2Jz2BsXOPK5aYcpEFlizRBCKMq4cno=",
			["Assembly-CSharp:AppraisalItemRegistry::Find|True|1|False|False(Assembly-CSharp:GameItem)->Assembly-CSharp:AppraisalItemType"] = "OrcjsCpVcHiPemcLnPN+OO7UvbJ4P2jFV6JyuRYmgWY=",
			["Assembly-CSharp:AppraisalHelper::GetCorrectBaseValue|True|1|False|False(Assembly-CSharp:GameItem)->bcl:System.Int32"] = "eDbxcPxoU0tFPXS8bdlqnBss4CFjgHCJ4FtA9hyX8qs=",
			["Assembly-CSharp:AppHandHelper::GetCorrectValue|True|1|False|False(Assembly-CSharp:GameItem)->bcl:System.Int32"] = "cERT2iMVUrjxNk14cQLFE3hG8J/nfNlBMa97cMdKd8c=",
			["Assembly-CSharp:AppHandHelper::IsDeluxeSet|True|1|False|False(bcl:System.String,bcl:System.String,bcl:System.String)->bcl:System.Boolean"] = "BWbgGvAwSlATqYqqI9dZ1MrVNxnaOsSmq/1JTFWdEaA=",
			["Assembly-CSharp:AppHandHelper::IsTacticalSet|True|1|False|False(bcl:System.String,bcl:System.String,bcl:System.String,bcl:System.String,bcl:System.String)->bcl:System.Boolean"] = "pWhjQd9jvxJPnjokOWEEB9bRTpFznildGR1V6rAw0A8=",
			["Assembly-CSharp:GameItem::GetTagReadonly|False|33|False|False(bcl:System.String)->Assembly-CSharp:TagState"] = "6uzU3jhGr3xcUKrzfqlCQUiWk92tcL5EK2BWnU5Tjr8=",
			["Assembly-CSharp:GameItem::IsTag|False|33|False|False(bcl:System.String)->bcl:System.Boolean"] = "dQYtxNVMm5PAv8CD0xptpQqbO5pdili2/zHuV1kQe+E=",
			["Assembly-CSharp:GameItem::get_modifiedState|False|33|False|False()->Assembly-CSharp:TagSystem"] = "VRPAaCZzKrVojG6kc/VrPAcxsdTr6cPGgpFudu6eSQc=",
			["Assembly-CSharp:GameItem::set_modifiedState|False|33|False|False(Assembly-CSharp:TagSystem)->bcl:System.Void"] = "n+aLqlBmZBVgH/PPLhooo+Yh1twEZO+mdc7Wd3vJvZA=",
			["Assembly-CSharp:PlasmaHelper::GetCorrectValue|True|1|False|False(Assembly-CSharp:GameItem)->bcl:System.Int32"] = "yUtK2cQrirQChtHqruSv+5GKTdu1jtifAVA0s6n6YWM=",
			["Assembly-CSharp:RibwichHelper+<>c__DisplayClass_0::.ctor|False|33|False|False()->ctor"] = "2Z0i6x2TTgTagmm2HBtgd59zo0sIt39EoL2i6NOrA/I=",
			["Assembly-CSharp:RibwichHelper+<>c__DisplayClass_0::<GetFacilityBonus>b__0|False|33|False|False(bcl:System.Int32)->bcl:System.Boolean"] = "gLs9Nta2DPh2LhcMJydNwoU5OxyIcDQogx5nN0ZdXgc=",
			["Assembly-CSharp:RibwichHelper+<>c__DisplayClass_0::<GetFacilityBonus>b__1|False|33|False|False(bcl:System.Int32)->bcl:System.Boolean"] = "UWya3hMVtfKOxzdi0tVXd5EULxHkNy9bA83oP05YWGQ=",
			["Assembly-CSharp:RibwichHelper::.cctor|True|1|False|False()->ctor"] = "AhYE2nyXBcp9+OHLqUoz/bZoPWHZXu1k3KouSMzvZx4=",
			["Assembly-CSharp:RibwichHelper::GetCorrectValue|True|1|False|False(Assembly-CSharp:GameItem)->bcl:System.Int32"] = "k0yNHpS5bDkHwjKLMiir9ujfT3/i9q7t0VhQMwpOiL8=",
			["Assembly-CSharp:RibwichHelper::GetFacilityBonus|True|1|False|False(bcl:System.Int32)->bcl:System.Int32"] = "ULExQtya97JgVILv+6qMLXaznmqPqzfp7eTcHjBKhfg=",
			["Assembly-CSharp:RibwichHelper::GetProductionPeriod|True|1|False|False(bcl:System.ValueTuple`2<bcl:System.Int32,bcl:System.Int32>)->bcl:System.Int32"] = "JjC5fSHGnKrW4Mt5EQcB2asLR7nSmDOwQfA+0TpU5aI=",
			["Assembly-CSharp:RibwichHelper::IsCounterfeit|True|1|False|False(Assembly-CSharp:GameItem)->bcl:System.Boolean"] = "OV34SV6WhQCtn8P/u2NeJNmOAYNf9XYXCWnzR+qDsbM=",
			["Assembly-CSharp:RibwichHelper::IsDeluxeEdition|True|1|False|False(Assembly-CSharp:GameItem)->bcl:System.Boolean"] = "52hai9VXX1n5zwFfGdrINGN64cETrD+SLOXBLDJ9BtQ=",
			["Assembly-CSharp:RibwichHelper::IsFirstOrLastProductionMonth|True|1|False|False(bcl:System.Int32,bcl:System.Int32)->bcl:System.Boolean"] = "2CFcR1XtjYvpw3xpFqV75d1+wnqxSAGnjOxVxDFUVag=",
			["Assembly-CSharp:RibwichHelper::IsFirstProduction|True|1|False|False(bcl:System.Int32)->bcl:System.Boolean"] = "buQJ/piHPh+9TzDh40GEI9MDFyIXAH3pZqv3SL/wiRA=",
			["Assembly-CSharp:RibwichHelper::IsOpened|True|1|False|False(Assembly-CSharp:GameItem)->bcl:System.Boolean"] = "N+PjbOFruNiv8HIFq4M49rR7vee0n+Ybvm2Z9J0fPho=",
			["Assembly-CSharp:RibwichHelper::IsValidDeluxeEdition|True|1|False|False(Assembly-CSharp:GameItem)->bcl:System.Boolean"] = "Lc711ILb44UWyB8ihQzhOAyOSsNtrgFaC9KGoOuAPQA=",
			["Assembly-CSharp:RibwichHelper::IsValidFacilityNumber|True|1|False|False(bcl:System.Int32)->bcl:System.Boolean"] = "WL8MweHjFOF91bXFrlbmmiPmqDCeBWpvNTSEb9ai9OM=",
			["Assembly-CSharp:RibwichHelper::IsValidProductionDate|True|1|False|False(bcl:System.Int32,bcl:System.Int32)->bcl:System.Boolean"] = "lybJ8pP/Mx4NO1lR53nxINvrtPvH5iIvJ+hAKxu/vYw=",
			["Assembly-CSharp:TagState::.ctor|False|33|False|False(bcl:System.String,bcl:System.String)->ctor"] = "4RIX2/nXbpEQYho8B5FnyKUlgJL0umMbZewyaAiNo/U=",
			["Assembly-CSharp:TagState::Clone|False|33|False|False()->Assembly-CSharp:TagState"] = "atFnIrHCSTWyIa6I2Gajc+3+m/tLzS9PR3K7hAaorIo=",
			["Assembly-CSharp:TagState::GetInt|False|33|False|False()->bcl:System.Int32"] = "HfjKW+F98kZtpOCI2CgeJ5wF+ZgMgkQpmvwSOxcolzg=",
			["Assembly-CSharp:TagState::GetString|False|33|False|False()->bcl:System.String"] = "FLosmJF9qBQmZR6CcsEVeE9Fpn5QjYl0veQn6pQMzCw=",
			["Assembly-CSharp:TagState::IsEnabled|False|33|False|False()->bcl:System.Boolean"] = "sk/F8gvAUFCy+PPyFdXgYVJWBldq+zLzy1CLG3vs13o=",
			["Assembly-CSharp:TagState::SetEnabled|False|33|False|False(bcl:System.Boolean)->Assembly-CSharp:TagState"] = "PFskHbD6kb5o5ypljLkiwN3bp9GL99lGYIRd+W1rKYQ=",
			["Assembly-CSharp:TagState::Set|False|33|False|False(Assembly-CSharp:TagState)->Assembly-CSharp:TagState"] = "/QuhIvmcox41+VHcll6Icae00oPo9KcboqbUEf3nC54=",
			["Assembly-CSharp:TagState::get_identifierName|False|33|True|True()->bcl:System.String"] = "KOGoTX+SbwI2J8Rf9GMNd2vwUwNSjazznjBi16w8aFA=",
			["Assembly-CSharp:TagState::get_identifier|False|33|True|True()->bcl:System.String"] = "Ct3X82lvXJh5hpsr3Qf6MeW14HpxQN/R42DrtLEI7Ss=",
			["Assembly-CSharp:TagState::get_valueString|False|33|False|False()->bcl:System.String"] = "FLnQOJ6+nMx/yRGI3rexQpDmarI2uaDOsqRy4qk5EHM=",
			["Assembly-CSharp:TagState::set_identifierName|False|33|True|True(bcl:System.String)->bcl:System.Void"] = "a1pJZ/wf90xNSc0fF/9WJQT4/t4Y/uxDQTTxDxZk5m8=",
			["Assembly-CSharp:TagState::set_identifier|False|33|True|True(bcl:System.String)->bcl:System.Void"] = "NX7nTyGju+bqUyfKQ+dGAjJHQIQ9auR37gkSQxv0gcw=",
			["Assembly-CSharp:TagState::set_valueString|False|33|False|False(bcl:System.String)->bcl:System.Void"] = "yMpop3P0WCgfpXbGVZny3DlASBuiCqxYfVf7HFrCKU4=",
			["Assembly-CSharp:TagSystem::.ctor|False|33|False|False()->ctor"] = "pgyDrmvAAiON6s5QYmk8skxATzg7zbmMcCiEA5y/eKw=",
			["Assembly-CSharp:TagSystem::GetTag|False|33|False|False(bcl:System.String)->Assembly-CSharp:TagState"] = "8qVnxdD3+C8yKcc6k0vKbsQ+6fZ+N0Vtj6POkAhfI6g=",
			["Assembly-CSharp:TagSystem::InitTagString|False|33|False|False(bcl:System.String)->bcl:System.Boolean"] = "2N9uIqVtk32jzLkQgm0jlrhAo3iTBg5XfcwgbZQhkZI=",
			["Assembly-CSharp:TagSystem::IsTag|False|33|False|False(bcl:System.String)->bcl:System.Boolean"] = "lKrg+TUApEfCyCzy4mACRm2n1NdK2ON4VphgbtbcJeo=",
			["Assembly-CSharp:TagSystem::StringToDisplayString|True|1|False|False(bcl:System.String)->bcl:System.String"] = "boOWcwPHjSd6e0WpcQfw3+bN/DW8TWkeRjc/NvLKiCs=",
			["Assembly-CSharp:TagSystem::get_dict|False|33|False|False()->bcl:System.Collections.Generic.Dictionary`2<bcl:System.String,Assembly-CSharp:TagState>"] = "ieLkwn6ze6c1xIr1eb2tiXO26tbwkpbwg21xPpRvPHg=",
			["Assembly-CSharp:TagSystem::set_dict|False|33|False|False(bcl:System.Collections.Generic.Dictionary`2<bcl:System.String,Assembly-CSharp:TagState>)->bcl:System.Void"] = "E2uO1EPyA7RRhH/wCYd/sgKYRlFgA4k6aHLi26zi0Fo="
		};
	}

	private static HashSet<string> MakeExternalCalls()
	{
		return new HashSet<string>
		{
			"UnityEngine.CoreModule:UnityEngine.Mathf::Max|True|1|False|False(bcl:System.Int32,bcl:System.Int32)->bcl:System.Int32", "bcl:System.Array::Exists<bcl:System.Int32>|True|1|False|False(bcl:System.Int32[],bcl:System.Predicate`1<bcl:System.Int32>)->bcl:System.Boolean", "bcl:System.Collections.Generic.CollectionExtensions::GetValueOrDefault<bcl:System.String><Assembly-CSharp:TagState>|True|1|False|False(bcl:System.Collections.Generic.IReadOnlyDictionary`2<bcl:System.String,Assembly-CSharp:TagState>,bcl:System.String)->Assembly-CSharp:TagState", "bcl:System.Collections.Generic.Dictionary`2<bcl:System.String,Assembly-CSharp:TagState>::.ctor|False|33|False|False()->ctor", "bcl:System.Collections.Generic.Dictionary`2<bcl:System.String,Assembly-CSharp:TagState>::Add|False|33|True|True(bcl:System.String,Assembly-CSharp:TagState)->bcl:System.Void", "bcl:System.Collections.Generic.Dictionary`2<bcl:System.String,Assembly-CSharp:TagState>::ContainsKey|False|33|True|True(bcl:System.String)->bcl:System.Boolean", "bcl:System.Collections.Generic.Dictionary`2<bcl:System.String,Assembly-CSharp:TagState>::get_Item|False|33|True|True(bcl:System.String)->Assembly-CSharp:TagState", "bcl:System.Object::.ctor|False|33|False|False()->ctor", "bcl:System.Predicate`1<bcl:System.Int32>::.ctor|False|33|False|False(bcl:System.Object,bcl:System.IntPtr)->ctor", "bcl:System.Runtime.CompilerServices.RuntimeHelpers::InitializeArray|True|1|False|False(bcl:System.Array,bcl:System.RuntimeFieldHandle)->bcl:System.Void",
			"bcl:System.String::Concat|True|1|False|False(bcl:System.String,bcl:System.String)->bcl:System.String", "bcl:System.String::op_Equality|True|1|False|False(bcl:System.String,bcl:System.String)->bcl:System.Boolean", "bcl:System.String::op_Inequality|True|1|False|False(bcl:System.String,bcl:System.String)->bcl:System.Boolean", "bcl:System.ValueTuple`2<bcl:System.Int32,bcl:System.Int32>::.ctor|False|33|False|False(bcl:System.Int32,bcl:System.Int32)->ctor"
		};
	}

	private static string PredicateHash(string tag)
	{
		return tag switch
		{
			"HAND_TAG" => "TaZ+h2tsmlzcLXfYD3L/J+Vik5a/D087bHgVV9O3reQ=", 
			"RIBWICH_TAG" => "nSt7TSanmlO2NvkZHtX+L3MtzikxfxQ4r3CYvJMxFjI=", 
			"PLASMA_CELL_TAG" => "w+jn64YKZIkRDtEAzHptXB92Nln3TIRmgRl9h3X3KxM=", 
			_ => null, 
		};
	}
}
