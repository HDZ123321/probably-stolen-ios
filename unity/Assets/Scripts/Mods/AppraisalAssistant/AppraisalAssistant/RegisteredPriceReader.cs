using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace AppraisalAssistant;

internal sealed class RegisteredPriceReader
{
	private sealed class LocalAddress
	{
		internal object[] Locals;

		internal int Index;
	}

	private readonly PriceSnapshot item;

	private readonly GameItem source;

	private int remaining = 20000;

	private readonly Dictionary<Type, bool> initializers = new Dictionary<Type, bool>();

	private static readonly Dictionary<MethodBase, List<SemanticMethod.Instruction>> Bodies = new Dictionary<MethodBase, List<SemanticMethod.Instruction>>();

	internal RegisteredPriceReader(PriceSnapshot snapshot, GameItem source)
	{
		item = snapshot;
		this.source = source;
	}

	internal object Read(Delegate rule)
	{
		if ((object)rule == null || rule.GetInvocationList().Length != 1)
		{
			throw Unsupported();
		}
		object obj;
		try
		{
			obj = Run(rule.Method, rule.Target, new object[1] { item }, 0);
		}
		catch (NotSupportedException ex)
		{
			throw Unsupported("rule=" + SemanticMethod.Signature(rule.Method) + "; " + ex.Message);
		}
		if (!(obj is int) && !(obj is bool))
		{
			throw Unsupported();
		}
		return obj;
	}

	private static Exception Unsupported(string detail = null)
	{
		return new NotSupportedException("Registered appraisal rule is not safely readable" + ((detail == null) ? "" : ("; " + detail)));
	}

	private static object StackValue(object value)
	{
		if (value is bool)
		{
			return ((bool)value) ? 1 : 0;
		}
		if (value is byte b)
		{
			return (int)b;
		}
		if (value is sbyte b2)
		{
			return (int)b2;
		}
		if (value is short num)
		{
			return (int)num;
		}
		if (value is ushort num2)
		{
			return (int)num2;
		}
		if (value is char c)
		{
			return (int)c;
		}
		if (value is uint num3)
		{
			return (int)num3;
		}
		if (value is ulong num4)
		{
			return (long)num4;
		}
		if (value is Enum)
		{
			return StackValue(Convert.ChangeType(value, Enum.GetUnderlyingType(value.GetType())));
		}
		return value;
	}

	private static bool Truth(object value)
	{
		if (value == null)
		{
			return false;
		}
		if (value is int num)
		{
			return num != 0;
		}
		if (value is long num2)
		{
			return num2 != 0;
		}
		if (value is bool)
		{
			return (bool)value;
		}
		if (value is float num3)
		{
			return num3 != 0f;
		}
		if (value is double num4)
		{
			return num4 != 0.0;
		}
		return true;
	}

	private static int Index(string op, object operand)
	{
		if (!op.EndsWith(".s", StringComparison.Ordinal))
		{
			switch (op)
			{
			default:
				return int.Parse(op.Substring(op.LastIndexOf('.') + 1));
			case "ldarg":
			case "ldloc":
			case "stloc":
				break;
			}
		}
		return (int)operand;
	}

	private static List<SemanticMethod.Instruction> Body(MethodBase method)
	{
		if (PriceCompatibility.HasPatches(method))
		{
			throw Unsupported("patched body: " + PriceCompatibility.PatchedMethod(method));
		}
		if (!Bodies.TryGetValue(method, out var value))
		{
			if (method.GetMethodBody() == null || method.GetMethodBody().ExceptionHandlingClauses.Count != 0)
			{
				throw Unsupported();
			}
			SemanticMethod.Describe(method, out var _, out value);
			if (value.Count > 4096)
			{
				throw Unsupported();
			}
			Bodies.Add(method, value);
		}
		return value;
	}

	private object Run(MethodInfo method, object receiver, object[] parameters, int depth)
	{
		if (depth > 24 || method.ReturnType.IsByRef || method.ReturnType.IsPointer)
		{
			throw Unsupported();
		}
		List<SemanticMethod.Instruction> list = Body(method);
		List<object> list2 = new List<object>();
		if (!method.IsStatic)
		{
			list2.Add(receiver);
		}
		list2.AddRange(parameters);
		object[] array = new object[method.GetMethodBody().LocalVariables.Count];
		foreach (LocalVariableInfo localVariable in method.GetMethodBody().LocalVariables)
		{
			array[localVariable.LocalIndex] = (localVariable.LocalType.IsValueType ? ((object)0) : null);
		}
		Stack<object> stack = new Stack<object>();
		int num = 0;
		while (num < list.Count)
		{
			if (--remaining < 0)
			{
				throw Unsupported();
			}
			SemanticMethod.Instruction instruction = list[num++];
			string name = instruction.Name;
			object operand = instruction.Operand;
			switch (name)
			{
			case "ret":
				if (!(method.ReturnType == typeof(void)))
				{
					return stack.Pop();
				}
				return null;
			case "ldnull":
				stack.Push(null);
				continue;
			case "ldstr":
				stack.Push(operand);
				continue;
			case "nop":
				continue;
			}
			if (name.StartsWith("ldc.", StringComparison.Ordinal))
			{
				stack.Push((name == "ldc.i4.m1") ? ((object)(-1)) : ((name.StartsWith("ldc.i4.", StringComparison.Ordinal) && name != "ldc.i4.s") ? ((object)int.Parse(name.Substring(7))) : operand));
				continue;
			}
			switch (name)
			{
			case "dup":
				stack.Push(stack.Peek());
				break;
			case "pop":
				stack.Pop();
				break;
			case "ldloca":
			case "ldloca.s":
				stack.Push(new LocalAddress
				{
					Locals = array,
					Index = (int)operand
				});
				break;
			default:
				if (!name.StartsWith("ldarg.", StringComparison.Ordinal))
				{
					if (name == "ldloc" || name == "ldloc.s" || name.StartsWith("ldloc.", StringComparison.Ordinal))
					{
						stack.Push(array[Index(name, operand)]);
						break;
					}
					if (name == "stloc" || name == "stloc.s" || name.StartsWith("stloc.", StringComparison.Ordinal))
					{
						array[Index(name, operand)] = stack.Pop();
						break;
					}
					switch (name)
					{
					case "ldfld":
					case "ldsfld":
					{
						FieldInfo fieldInfo = (FieldInfo)instruction.Member;
						object obj5 = ((name == "ldfld") ? stack.Pop() : null);
						if (name == "ldsfld" && (fieldInfo.DeclaringType.Assembly == typeof(GameItem).Assembly || (fieldInfo.DeclaringType.Namespace ?? "").StartsWith("Unity", StringComparison.Ordinal)))
						{
							throw Unsupported();
						}
						if (name == "ldsfld" && !SafeInitializer(fieldInfo.DeclaringType, new HashSet<Type>()))
						{
							throw Unsupported();
						}
						stack.Push(StackValue(fieldInfo.GetValue(obj5)));
						break;
					}
					case "ldlen":
						stack.Push(((Array)stack.Pop()).Length);
						break;
					default:
						if (name.StartsWith("ldelem", StringComparison.Ordinal) && name != "ldelema")
						{
							int index = Convert.ToInt32(stack.Pop());
							stack.Push(StackValue(((Array)stack.Pop()).GetValue(index)));
							break;
						}
						switch (name)
						{
						case "call":
						case "callvirt":
						{
							MethodInfo methodInfo = instruction.Member as MethodInfo;
							if (methodInfo == null || (name == "callvirt" && methodInfo.IsVirtual && methodInfo.DeclaringType != typeof(GameItem) && methodInfo.DeclaringType != typeof(Dictionary<string, TagState>)))
							{
								throw Unsupported();
							}
							object[] array3 = new object[methodInfo.GetParameters().Length];
							for (int num11 = array3.Length - 1; num11 >= 0; num11--)
							{
								array3[num11] = stack.Pop();
							}
							object obj4 = (methodInfo.IsStatic ? null : stack.Pop());
							if (!methodInfo.IsStatic && obj4 == null)
							{
								throw new NullReferenceException();
							}
							object value = Call(methodInfo, obj4, array3, depth + 1);
							if (methodInfo.ReturnType != typeof(void))
							{
								stack.Push(StackValue(value));
							}
							break;
						}
						case "br":
						case "br.s":
							num = Jump(list, (int)operand);
							break;
						case "brtrue":
						case "brtrue.s":
						case "brfalse":
						case "brfalse.s":
							if (Truth(stack.Pop()) == name.StartsWith("brtrue", StringComparison.Ordinal))
							{
								num = Jump(list, (int)operand);
							}
							break;
						case "switch":
						{
							int num10 = Convert.ToInt32(stack.Pop());
							int[] array2 = (int[])operand;
							if (num10 >= 0 && num10 < array2.Length)
							{
								num = Jump(list, array2[num10]);
							}
							break;
						}
						default:
							if (!name.StartsWith("cgt", StringComparison.Ordinal) && !name.StartsWith("clt", StringComparison.Ordinal) && !name.StartsWith("beq", StringComparison.Ordinal) && !name.StartsWith("bne", StringComparison.Ordinal) && !name.StartsWith("bge", StringComparison.Ordinal) && !name.StartsWith("bgt", StringComparison.Ordinal) && !name.StartsWith("ble", StringComparison.Ordinal) && !name.StartsWith("blt", StringComparison.Ordinal))
							{
								if (name == "neg" || name == "not")
								{
									if (stack.Pop() is int num2)
									{
										stack.Push((name == "neg") ? (-num2) : (~num2));
										break;
									}
									throw Unsupported();
								}
								if (name.StartsWith("conv.", StringComparison.Ordinal))
								{
									object obj = stack.Pop();
									if (obj == null || !obj.GetType().IsPrimitive)
									{
										throw Unsupported();
									}
									switch (name)
									{
									case "conv.i4":
										stack.Push((int)((obj is float || obj is double) ? ((int)Convert.ToDouble(obj)) : Convert.ToInt64(obj)));
										break;
									case "conv.i8":
										stack.Push((obj is float || obj is double) ? ((long)Convert.ToDouble(obj)) : Convert.ToInt64(obj));
										break;
									case "conv.r4":
										stack.Push(Convert.ToSingle(obj));
										break;
									case "conv.r8":
										stack.Push(Convert.ToDouble(obj));
										break;
									default:
										throw Unsupported();
									}
									break;
								}
								switch (name)
								{
								case "add":
								case "sub":
								case "mul":
								case "div":
								case "rem":
								case "and":
								case "or":
								case "xor":
								case "shl":
								case "shr":
								{
									object obj2 = stack.Pop();
									object obj3 = stack.Pop();
									if (obj3 is long num3 && (obj2 is long || ((name == "shl" || name == "shr") && obj2 is int)))
									{
										long num4 = Convert.ToInt64(obj2);
										switch (name)
										{
										case "add":
											stack.Push(num3 + num4);
											break;
										case "sub":
											stack.Push(num3 - num4);
											break;
										case "mul":
											stack.Push(num3 * num4);
											break;
										case "div":
											stack.Push(num3 / num4);
											break;
										case "rem":
											stack.Push(num3 % num4);
											break;
										case "and":
											stack.Push(num3 & num4);
											break;
										case "or":
											stack.Push(num3 | num4);
											break;
										case "xor":
											stack.Push(num3 ^ num4);
											break;
										case "shl":
											stack.Push(num3 << (int)num4);
											break;
										case "shr":
											stack.Push(num3 >> (int)num4);
											break;
										}
										break;
									}
									if ((obj3 is float && obj2 is float) || (obj3 is double && obj2 is double))
									{
										double num5 = Convert.ToDouble(obj3);
										double num6 = Convert.ToDouble(obj2);
										double num7 = name switch
										{
											"add" => num5 + num6, 
											"sub" => num5 - num6, 
											"mul" => num5 * num6, 
											"div" => num5 / num6, 
											"rem" => num5 % num6, 
											_ => throw Unsupported(), 
										};
										stack.Push((obj3 is float) ? ((object)(float)num7) : ((object)num7));
										break;
									}
									if (!(obj3 is int num8) || !(obj2 is int num9))
									{
										throw Unsupported();
									}
									switch (name)
									{
									case "add":
										stack.Push(num8 + num9);
										break;
									case "sub":
										stack.Push(num8 - num9);
										break;
									case "mul":
										stack.Push(num8 * num9);
										break;
									case "div":
										stack.Push(num8 / num9);
										break;
									case "rem":
										stack.Push(num8 % num9);
										break;
									case "and":
										stack.Push(num8 & num9);
										break;
									case "or":
										stack.Push(num8 | num9);
										break;
									case "xor":
										stack.Push(num8 ^ num9);
										break;
									case "shl":
										stack.Push(num8 << num9);
										break;
									case "shr":
										stack.Push(num8 >> num9);
										break;
									}
									break;
								}
								default:
									throw Unsupported("instruction=" + name + "; method=" + SemanticMethod.Signature(method));
								}
								break;
							}
							goto case "ceq";
						case "ceq":
						{
							object right = stack.Pop();
							int num12 = Compare(stack.Pop(), right, name.Contains(".un"));
							bool flag = ((name.StartsWith("ceq", StringComparison.Ordinal) || name.StartsWith("beq", StringComparison.Ordinal)) ? (num12 == 0) : (name.StartsWith("bne", StringComparison.Ordinal) ? (num12 != 0) : (name.StartsWith("bge", StringComparison.Ordinal) ? (num12 >= 0) : (name.StartsWith("ble", StringComparison.Ordinal) ? (num12 <= 0) : ((name.StartsWith("cgt", StringComparison.Ordinal) || name.StartsWith("bgt", StringComparison.Ordinal)) ? (num12 > 0) : (num12 < 0))))));
							if (name[0] == 'c')
							{
								stack.Push(flag ? 1 : 0);
							}
							else if (flag)
							{
								num = Jump(list, (int)operand);
							}
							break;
						}
						}
						break;
					}
					break;
				}
				goto case "ldarg";
			case "ldarg":
			case "ldarg.s":
				stack.Push(list2[Index(name, operand)]);
				break;
			}
		}
		throw Unsupported();
	}

	private static int Jump(List<SemanticMethod.Instruction> body, int offset)
	{
		int num = body.FindIndex((SemanticMethod.Instruction i) => i.Offset == offset);
		if (num < 0)
		{
			throw Unsupported();
		}
		return num;
	}

	private static int Compare(object left, object right, bool unsigned)
	{
		if (left == null || right == null)
		{
			if (left != right)
			{
				if (left != null)
				{
					return 1;
				}
				return -1;
			}
			return 0;
		}
		if (left is int num && right is int value)
		{
			if (!unsigned)
			{
				return num.CompareTo(value);
			}
			uint num2 = (uint)num;
			return num2.CompareTo((uint)value);
		}
		if (left is long num3 && right is long value2)
		{
			if (!unsigned)
			{
				return num3.CompareTo(value2);
			}
			ulong num4 = (ulong)num3;
			return num4.CompareTo((ulong)value2);
		}
		if (left is float f && right is float num5)
		{
			if (float.IsNaN(f) || float.IsNaN(num5))
			{
				throw Unsupported();
			}
			return f.CompareTo(num5);
		}
		if (left is double d && right is double num6)
		{
			if (double.IsNaN(d) || double.IsNaN(num6))
			{
				throw Unsupported();
			}
			return d.CompareTo(num6);
		}
		if (left.GetType().IsValueType || right.GetType().IsValueType)
		{
			throw Unsupported();
		}
		if (left != right)
		{
			return 1;
		}
		return 0;
	}

	private object Call(MethodInfo method, object target, object[] values, int depth)
	{
		if (PriceCompatibility.HasPatches(method))
		{
			throw Unsupported("patched call: " + PriceCompatibility.PatchedMethod(method));
		}
		Type declaringType = method.DeclaringType;
		if ((declaringType == typeof(GameItem) && (method.Name == "IsTag" || method.Name == "GetTagReadonly") && target == item) || (declaringType == typeof(TagState) && (method.Name == "GetInt" || method.Name == "GetString" || method.Name == "IsEnabled")))
		{
			if (!PriceCompatibility.ReadMethodVerified(method, out var reason))
			{
				throw Unsupported(reason);
			}
			return method.Invoke(target, values);
		}
		if (declaringType == typeof(GameItem) && target == item && method.Name == "get_modifiedState")
		{
			if (!PriceCompatibility.ReadMethodVerified(method, out var reason2))
			{
				throw Unsupported(reason2);
			}
			return ((GameItem)item).modifiedState;
		}
		if (declaringType == typeof(TagSystem) && target == ((GameItem)item).modifiedState && method.Name == "get_dict")
		{
			if (!PriceCompatibility.ReadMethodVerified(method, out var reason3))
			{
				throw Unsupported(reason3);
			}
			return ((GameItem)item).modifiedState.dict;
		}
		if (declaringType == typeof(Dictionary<string, TagState>) && target == ((GameItem)item).modifiedState.dict)
		{
			if (method.Name == "TryGetValue" && values.Length == 2 && values[0] is string key && values[1] is LocalAddress localAddress)
			{
				TagState value;
				bool num = ((GameItem)item).modifiedState.dict.TryGetValue(key, out value);
				localAddress.Locals[localAddress.Index] = value;
				return num;
			}
			if (method.Name == "ContainsKey" && values.Length == 1 && values[0] is string key2)
			{
				return ((GameItem)item).modifiedState.dict.ContainsKey(key2);
			}
			if (method.Name == "get_Item" && values.Length == 1 && values[0] is string key3)
			{
				return ((GameItem)item).modifiedState.dict[key3];
			}
			throw Unsupported();
		}
		if (declaringType == typeof(GameItem) && target == item && method.Name.StartsWith("get_", StringComparison.Ordinal) && method.ReturnType != typeof(void))
		{
			if (method.Name == "get_name" && ((object)source).GetType() != typeof(GameItemElement))
			{
				throw Unsupported();
			}
			if (method.GetParameters().Length != 0 || (!method.ReturnType.IsPrimitive && method.ReturnType != typeof(string)))
			{
				throw Unsupported("scalar property: " + SemanticMethod.Signature(method));
			}
			FieldInfo fieldInfo = PriceSnapshot.ScalarField(method, Body(method));
			switch (method.Name)
			{
			case "get_identifier":
			case "get_name":
			case "get_unitCount":
			case "get_unitValue":
			case "get_unitBaseValue":
				return fieldInfo.GetValue(source);
			default:
				return fieldInfo.GetValue(item);
			}
		}
		if (declaringType == typeof(Math) && method.IsStatic && method.ReturnType.IsPrimitive)
		{
			ParameterInfo[] parameters = method.GetParameters();
			foreach (ParameterInfo parameterInfo in parameters)
			{
				if (!parameterInfo.ParameterType.IsPrimitive || parameterInfo.ParameterType.IsByRef)
				{
					throw Unsupported();
				}
			}
			return method.Invoke(null, values);
		}
		if (declaringType == typeof(string) && (method.Name == "op_Equality" || method.Name == "op_Inequality" || method.Name == "Equals" || method.Name == "Concat" || method.Name == "StartsWith" || method.Name == "EndsWith" || method.Name == "get_Length"))
		{
			ParameterInfo[] parameters = method.GetParameters();
			foreach (ParameterInfo parameterInfo2 in parameters)
			{
				if (parameterInfo2.ParameterType != typeof(string) && parameterInfo2.ParameterType != typeof(StringComparison))
				{
					throw Unsupported();
				}
			}
			return method.Invoke(target, values);
		}
		if (declaringType.Assembly == typeof(GameItem).Assembly || declaringType.Assembly == typeof(string).Assembly || declaringType.Namespace == "System" || (declaringType.Namespace ?? "").StartsWith("System.", StringComparison.Ordinal) || (declaringType.Namespace ?? "").StartsWith("Unity", StringComparison.Ordinal))
		{
			throw Unsupported();
		}
		return Run(method, target, values, depth);
	}

	private bool SafeInitializer(Type type, HashSet<Type> path)
	{
		if (initializers.TryGetValue(type, out var value))
		{
			return value;
		}
		if (type.TypeInitializer == null)
		{
			return true;
		}
		if (!path.Add(type))
		{
			return false;
		}
		value = SafeConstruction(type.TypeInitializer, type, new HashSet<MethodBase>());
		path.Remove(type);
		initializers[type] = value;
		return value;
	}

	private static bool SafeConstruction(MethodBase method, Type owner, HashSet<MethodBase> path)
	{
		if (!path.Add(method))
		{
			return false;
		}
		try
		{
			foreach (SemanticMethod.Instruction item in Body(method))
			{
				string name = item.Name;
				if (name == "newarr")
				{
					List<SemanticMethod.Instruction> list = Body(method);
					int num = list.IndexOf(item);
					if (num == 0)
					{
						return false;
					}
					SemanticMethod.Instruction instruction = list[num - 1];
					int result;
					int num2 = ((instruction.Name == "ldc.i4" || instruction.Name == "ldc.i4.s") ? ((int)instruction.Operand) : ((instruction.Name.StartsWith("ldc.i4.", StringComparison.Ordinal) && int.TryParse(instruction.Name.Substring(7), out result)) ? result : (-1)));
					if (num2 < 0 || num2 > 4096)
					{
						return false;
					}
					continue;
				}
				switch (name)
				{
				case "nop":
				case "ret":
				case "dup":
				case "ldnull":
				case "ldstr":
				case "newarr":
				case "ldtoken":
					continue;
				}
				if (name.StartsWith("ldc.", StringComparison.Ordinal) || name.StartsWith("ldarg.", StringComparison.Ordinal) || name.StartsWith("stelem.", StringComparison.Ordinal) || (name == "stsfld" && method.IsStatic && ((FieldInfo)item.Member).DeclaringType == owner) || (name == "stfld" && !method.IsStatic && ((FieldInfo)item.Member).DeclaringType == owner))
				{
					continue;
				}
				if (name != "call" && name != "newobj")
				{
					return false;
				}
				MethodBase methodBase = item.Member as MethodBase;
				if (methodBase == null || PriceCompatibility.HasPatches(methodBase))
				{
					return false;
				}
				if (methodBase.DeclaringType == typeof(object) && methodBase.IsConstructor && methodBase.GetParameters().Length == 0)
				{
					continue;
				}
				ParameterInfo[] parameters;
				if (methodBase.DeclaringType == typeof(string) && methodBase.Name == "Concat")
				{
					parameters = methodBase.GetParameters();
					for (int i = 0; i < parameters.Length; i++)
					{
						if (parameters[i].ParameterType != typeof(string))
						{
							return false;
						}
					}
					continue;
				}
				if (methodBase.DeclaringType == typeof(RuntimeHelpers) && methodBase.Name == "InitializeArray")
				{
					continue;
				}
				Type declaringType = methodBase.DeclaringType;
				if (methodBase.IsConstructor && methodBase.GetParameters().Length == 0 && declaringType.IsGenericType)
				{
					Type genericTypeDefinition = declaringType.GetGenericTypeDefinition();
					if (genericTypeDefinition == typeof(Dictionary<, >) || genericTypeDefinition == typeof(List<>) || genericTypeDefinition == typeof(HashSet<>) || genericTypeDefinition == typeof(ConditionalWeakTable<, >))
					{
						continue;
					}
				}
				if (!methodBase.IsConstructor || methodBase.IsStatic || methodBase.DeclaringType.Assembly != owner.Assembly)
				{
					return false;
				}
				parameters = methodBase.GetParameters();
				foreach (ParameterInfo parameterInfo in parameters)
				{
					if (parameterInfo.ParameterType != typeof(string) && !parameterInfo.ParameterType.IsPrimitive)
					{
						return false;
					}
				}
				if (declaringType.TypeInitializer != null || !SafeConstruction(methodBase, declaringType, path))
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
}
