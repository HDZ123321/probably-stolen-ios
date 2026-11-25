// Compile-time stand-in for HarmonyLib.
//
// iOS has no JIT, so Harmony's runtime patching cannot work there: it rewrites
// method bodies through MonoMod, which needs to emit executable code at runtime.
// On top of that, 0Harmony.dll contains
// MonoMod.Core.Interop.CoreCLR/V60/RelativeFixupPointer::FIXUP_POINTER_INDIRECTION,
// an IntPtr constant field that IL2CPP refuses to give metadata for ("Cannot
// create a constant value for types of System.IntPtr"), so the assembly cannot
// even be shipped in an iOS player.
//
// The mods are therefore compiled into Assembly-CSharp instead of being loaded
// from DLLs (see Assets/Scripts/Mods). Their [HarmonyPatch] declarations and
// harmony.Patch(...) calls still have to compile, so this file provides the API
// surface they use, backed by a real registry:
//
//   * Harmony.Patch / PatchAll record (target, patch method, kind, priority)
//     into HarmonyRegistry instead of rewriting IL.
//   * Each patched game method is compiled with a wrapper that renames the
//     original to <Name>_Orig and asks HarmonyInvoker to run the registered
//     prefixes/postfixes/finalizers around that original. The wrappers are
//     written into the game sources themselves (Assembly-CSharp/*.cs) by
//     port/ModCompileCheck/gen_wrappers.py; rebuild.py regenerates them from
//     BASE_COMMIT so the generator never wraps its own output.
//   * Transpilers cannot run at compile time either, so the three mods that use
//     one are rewritten by hand at the call sites they used to patch; the
//     transpiler methods stay declared so the sources compile unchanged.
//
// Because the baked wrappers are the only patch path, the shim is compiled on
// every platform, not just iOS, so the editor and the device behave the same.
// 0Harmony.dll ships as 0Harmony.dll.disabled: Unity only imports *.dll, so the
// rename keeps it out of the compile entirely instead of relying on per-platform
// importer flags, which still fed it to csc as a reference.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;

namespace HarmonyLib
{
    public enum HarmonyPatchType
    {
        All = 0,
        Prefix = 1,
        Postfix = 2,
        Transpiler = 3,
        Finalizer = 4,
        ReversePatch = 5
    }

    public enum MethodType
    {
        Normal = 0,
        Getter = 1,
        Setter = 2,
        Constructor = 3,
        StaticConstructor = 4,
        Enumerator = 5,
        Async = 6
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class HarmonyPatch : HarmonyAttribute
    {
        public HarmonyPatch()
        {
        }

        public HarmonyPatch(Type declaringType)
        {
            info.declaringType = declaringType;
        }

        public HarmonyPatch(Type declaringType, string methodName)
        {
            info.declaringType = declaringType;
            info.methodName = methodName;
        }

        public HarmonyPatch(Type declaringType, string methodName, params Type[] argumentTypes)
        {
            info.declaringType = declaringType;
            info.methodName = methodName;
            info.argumentTypes = argumentTypes;
        }

        public HarmonyPatch(Type declaringType, Type[] argumentTypes)
        {
            info.declaringType = declaringType;
            info.argumentTypes = argumentTypes;
        }

        public HarmonyPatch(string methodName)
        {
            info.methodName = methodName;
        }

        public HarmonyPatch(string methodName, params Type[] argumentTypes)
        {
            info.methodName = methodName;
            info.argumentTypes = argumentTypes;
        }

        public HarmonyPatch(MethodType methodType)
        {
            info.methodType = methodType;
        }

        public HarmonyPatch(Type declaringType, MethodType methodType)
        {
            info.declaringType = declaringType;
            info.methodType = methodType;
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
    public class HarmonyAttribute : Attribute
    {
        public HarmonyMethod info = new HarmonyMethod();
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class HarmonyPriority : HarmonyAttribute
    {
        public HarmonyPriority(int priority)
        {
            info.priority = priority;
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class HarmonyBefore : HarmonyAttribute
    {
        public HarmonyBefore(params string[] before)
        {
            info.before = before;
        }
    }

    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public class HarmonyAfter : HarmonyAttribute
    {
        public HarmonyAfter(params string[] after)
        {
            info.after = after;
        }
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class HarmonyPrepare : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class HarmonyCleanup : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class HarmonyTargetMethod : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class HarmonyTargetMethods : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class HarmonyPrefix : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class HarmonyPostfix : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class HarmonyTranspiler : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class HarmonyFinalizer : Attribute
    {
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class HarmonyReversePatch : Attribute
    {
    }

    public class HarmonyMethod
    {
        public MethodInfo method;
        public Type declaringType;
        public string methodName;
        public MethodType? methodType;
        public Type[] argumentTypes;
        public int priority = -1;
        public string[] before;
        public string[] after;
        public HarmonyPatchType? patchType;

        public HarmonyMethod()
        {
        }

        public HarmonyMethod(MethodInfo method)
        {
            this.method = method;
        }

        public HarmonyMethod(MethodInfo method, int priority, string[] before, string[] after, bool? debug)
        {
            this.method = method;
            this.priority = priority;
            this.before = before;
            this.after = after;
        }

        public static HarmonyMethod Merge(HarmonyMethod master, HarmonyMethod detail)
        {
            if (master == null)
            {
                return detail;
            }
            if (detail == null)
            {
                return master;
            }
            HarmonyMethod merged = new HarmonyMethod(master.method ?? detail.method)
            {
                declaringType = master.declaringType ?? detail.declaringType,
                methodName = master.methodName ?? detail.methodName,
                methodType = master.methodType ?? detail.methodType,
                argumentTypes = master.argumentTypes ?? detail.argumentTypes,
                before = master.before ?? detail.before,
                after = master.after ?? detail.after,
                patchType = master.patchType ?? detail.patchType
            };
            merged.priority = master.priority >= 0 ? master.priority : detail.priority;
            return merged;
        }
    }

    public class CodeInstruction
    {
        public OpCode opcode;
        public object operand;
        public List<Label> labels = new List<Label>();
        public List<ExceptionBlock> blocks = new List<ExceptionBlock>();

        public CodeInstruction(OpCode opcode, object operand = null)
        {
            this.opcode = opcode;
            this.operand = operand;
        }

        public CodeInstruction(CodeInstruction instruction)
        {
            opcode = instruction.opcode;
            operand = instruction.operand;
            labels = new List<Label>(instruction.labels);
            blocks = new List<ExceptionBlock>(instruction.blocks);
        }

        public CodeInstruction Clone()
        {
            return new CodeInstruction(this);
        }

        public CodeInstruction Clone(OpCode opcode)
        {
            CodeInstruction clone = Clone();
            clone.opcode = opcode;
            return clone;
        }
    }

    public struct Label
    {
        public int index;
    }

    public struct ExceptionBlock
    {
        public int blockType;
    }

    public static class CodeInstructionExtensions
    {
        public static bool Calls(this CodeInstruction instruction, MethodInfo method)
        {
            if (instruction == null)
            {
                throw new ArgumentNullException("instruction");
            }
            return instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt
                ? instruction.operand as MethodInfo == method
                : false;
        }

        public static bool LoadsField(this CodeInstruction instruction, FieldInfo field, bool byAddress = false)
        {
            if (instruction == null)
            {
                throw new ArgumentNullException("instruction");
            }
            if (instruction.operand as FieldInfo != field)
            {
                return false;
            }
            if (byAddress)
            {
                return instruction.opcode == OpCodes.Ldflda;
            }
            return instruction.opcode == OpCodes.Ldfld;
        }

        public static bool StoresField(this CodeInstruction instruction, FieldInfo field)
        {
            return instruction.operand as FieldInfo == field && instruction.opcode == OpCodes.Stfld;
        }

        public static CodeInstruction Call(this CodeInstruction instruction, MethodInfo method)
        {
            return instruction.Clone(OpCodes.Call).SetOperand(method);
        }

        public static CodeInstruction SetOperand(this CodeInstruction instruction, object operand)
        {
            instruction.operand = operand;
            return instruction;
        }

        public static bool IsLdarg(this CodeInstruction instruction, int index)
        {
            if (instruction.opcode == OpCodes.Ldarg_0)
            {
                return index == 0;
            }
            if (instruction.opcode == OpCodes.Ldarg_1)
            {
                return index == 1;
            }
            if (instruction.opcode == OpCodes.Ldarg_2)
            {
                return index == 2;
            }
            if (instruction.opcode == OpCodes.Ldarg_3)
            {
                return index == 3;
            }
            if (instruction.opcode == OpCodes.Ldarg || instruction.opcode == OpCodes.Ldarg_S)
            {
                if (instruction.operand is int value)
                {
                    return value == index;
                }
                if (instruction.operand is ParameterInfo parameter)
                {
                    return parameter.Position == index;
                }
            }
            return false;
        }
    }

    public class Patch
    {
        public MethodInfo PatchMethod;
        public int priority = 400;
        public string owner;
        public HarmonyPatchType patchType;
        public string[] before;
        public string[] after;

        public MethodInfo GetMethod(MethodBase original)
        {
            return PatchMethod;
        }
    }

    public class Patches
    {
        public readonly List<Patch> Prefixes = new List<Patch>();
        public readonly List<Patch> Postfixes = new List<Patch>();
        public readonly List<Patch> Transpilers = new List<Patch>();
        public readonly List<Patch> Finalizers = new List<Patch>();

        public List<string> Owners
        {
            get
            {
                List<string> owners = new List<string>();
                Collect(Prefixes, owners);
                Collect(Postfixes, owners);
                Collect(Transpilers, owners);
                Collect(Finalizers, owners);
                return owners;
            }
        }

        private static void Collect(List<Patch> patches, List<string> owners)
        {
            for (int i = 0; i < patches.Count; i++)
            {
                if (patches[i].owner != null && !owners.Contains(patches[i].owner))
                {
                    owners.Add(patches[i].owner);
                }
            }
        }
    }

    /// <summary>
    /// The patch table the baked wrappers consult. Method bodies are not rewritten
    /// at runtime here; the wrapper compiled around each patched original does the
    /// dispatch, so this registry only has to answer "which patches apply".
    /// </summary>
    public static class HarmonyRegistry
    {
        private static readonly Dictionary<MethodBase, Patches> tables = new Dictionary<MethodBase, Patches>();

        public static Patches Get(MethodBase method)
        {
            if (method == null)
            {
                return null;
            }
            tables.TryGetValue(method, out Patches patches);
            return patches;
        }

        public static Patches GetOrCreate(MethodBase method)
        {
            Patches patches;
            if (!tables.TryGetValue(method, out patches))
            {
                patches = new Patches();
                tables[method] = patches;
            }
            return patches;
        }

        public static void Add(MethodBase method, Patch patch)
        {
            if (method == null || patch == null || patch.PatchMethod == null)
            {
                return;
            }
            Patches patches = GetOrCreate(method);
            List<Patch> list;
            switch (patch.patchType)
            {
                case HarmonyPatchType.Prefix:
                    list = patches.Prefixes;
                    break;
                case HarmonyPatchType.Postfix:
                    list = patches.Postfixes;
                    break;
                case HarmonyPatchType.Transpiler:
                    list = patches.Transpilers;
                    break;
                case HarmonyPatchType.Finalizer:
                    list = patches.Finalizers;
                    break;
                default:
                    return;
            }
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].PatchMethod == patch.PatchMethod && list[i].owner == patch.owner)
                {
                    return;
                }
            }
            list.Add(patch);
            // Higher priority runs earlier for prefixes and later for postfixes.
            list.Sort(delegate (Patch a, Patch b) { return b.priority.CompareTo(a.priority); });
        }

        public static void Remove(MethodBase method, string owner, HarmonyPatchType type)
        {
            Patches patches = Get(method);
            if (patches == null)
            {
                return;
            }
            if (type == HarmonyPatchType.All || type == HarmonyPatchType.Prefix)
            {
                patches.Prefixes.RemoveAll(delegate (Patch p) { return owner == null || p.owner == owner; });
            }
            if (type == HarmonyPatchType.All || type == HarmonyPatchType.Postfix)
            {
                patches.Postfixes.RemoveAll(delegate (Patch p) { return owner == null || p.owner == owner; });
            }
            if (type == HarmonyPatchType.All || type == HarmonyPatchType.Transpiler)
            {
                patches.Transpilers.RemoveAll(delegate (Patch p) { return owner == null || p.owner == owner; });
            }
            if (type == HarmonyPatchType.All || type == HarmonyPatchType.Finalizer)
            {
                patches.Finalizers.RemoveAll(delegate (Patch p) { return owner == null || p.owner == owner; });
            }
            if (patches.Owners.Count == 0)
            {
                tables.Remove(method);
            }
        }

        public static void RemoveAll(string owner)
        {
            List<MethodBase> keys = new List<MethodBase>(tables.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                Remove(keys[i], owner, HarmonyPatchType.All);
            }
        }

        public static IEnumerable<MethodBase> PatchedMethods()
        {
            return tables.Keys;
        }

        public static bool HasPatches(string owner)
        {
            foreach (KeyValuePair<MethodBase, Patches> entry in tables)
            {
                if (entry.Value.Owners.Contains(owner))
                {
                    return true;
                }
            }
            return false;
        }
    }

    public class Harmony
    {
        private static readonly Dictionary<string, Harmony> instances = new Dictionary<string, Harmony>();

        private readonly string id;

        public Harmony(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Harmony id must not be empty", "id");
            }
            this.id = id;
            instances[id] = this;
        }

        public Harmony(MethodBase original)
            : this(original != null ? original.DeclaringType.FullName : "harmony")
        {
        }

        public string Id
        {
            get { return id; }
        }

        public static Harmony GetInstance(string id)
        {
            instances.TryGetValue(id, out Harmony instance);
            return instance;
        }

        public void Patch(MethodBase original, HarmonyMethod prefix = null, HarmonyMethod postfix = null,
                          HarmonyMethod transpiler = null, HarmonyMethod finalizer = null)
        {
            if (original == null)
            {
                throw new ArgumentNullException("original");
            }
            AddOne(original, prefix, HarmonyPatchType.Prefix);
            AddOne(original, postfix, HarmonyPatchType.Postfix);
            AddOne(original, transpiler, HarmonyPatchType.Transpiler);
            AddOne(original, finalizer, HarmonyPatchType.Finalizer);
        }

        public MethodInfo Patch(MethodBase original, HarmonyMethod prefix, HarmonyMethod postfix,
                                HarmonyMethod transpiler, HarmonyMethod finalizer, bool unused)
        {
            Patch(original, prefix, postfix, transpiler, finalizer);
            return original as MethodInfo;
        }

        private void AddOne(MethodBase original, HarmonyMethod method, HarmonyPatchType type)
        {
            if (method == null)
            {
                return;
            }
            Patch patch = new Patch
            {
                PatchMethod = method.method,
                priority = method.priority >= 0 ? method.priority : 400,
                owner = id,
                patchType = type,
                before = method.before,
                after = method.after
            };
            HarmonyRegistry.Add(original, patch);
        }

        public void PatchAll()
        {
            PatchAll(Assembly.GetCallingAssembly());
        }

        public void PatchAll(Assembly assembly)
        {
            if (assembly == null)
            {
                return;
            }
            Type[] types = assembly.GetTypes();
            for (int i = 0; i < types.Length; i++)
            {
                if (types[i].GetCustomAttributes(typeof(HarmonyPatch), true).Length != 0)
                {
                    PatchClassProcessor processor = new PatchClassProcessor(this, types[i]);
                    processor.Patch();
                }
            }
        }

        public PatchClassProcessor CreateClassProcessor(Type type)
        {
            return new PatchClassProcessor(this, type);
        }

        public IEnumerable<MethodBase> GetPatchedMethods()
        {
            return HarmonyRegistry.PatchedMethods();
        }

        public static bool HasAnyPatches(string harmonyId)
        {
            return HarmonyRegistry.HasPatches(harmonyId);
        }

        public void UnpatchAll()
        {
            HarmonyRegistry.RemoveAll(id);
        }

        public void UnpatchAll(string harmonyId)
        {
            HarmonyRegistry.RemoveAll(harmonyId);
        }

        public void Unpatch(MethodBase original, MethodInfo patch)
        {
            Patches patches = HarmonyRegistry.Get(original);
            if (patches == null)
            {
                return;
            }
            patches.Prefixes.RemoveAll(delegate (Patch p) { return p.PatchMethod == patch; });
            patches.Postfixes.RemoveAll(delegate (Patch p) { return p.PatchMethod == patch; });
            patches.Transpilers.RemoveAll(delegate (Patch p) { return p.PatchMethod == patch; });
            patches.Finalizers.RemoveAll(delegate (Patch p) { return p.PatchMethod == patch; });
        }

        public void Unpatch(MethodBase original, HarmonyPatchType type, string harmonyId = null)
        {
            HarmonyRegistry.Remove(original, harmonyId, type);
        }

        public static Patches GetPatchInfo(MethodBase method)
        {
            return HarmonyRegistry.Get(method);
        }

        public static MethodBase GetOriginalMethod(MethodInfo replacement)
        {
            if (replacement == null)
            {
                return null;
            }
            Type declaring = replacement.DeclaringType;
            if (declaring == null)
            {
                return null;
            }
            return declaring.GetMethod(replacement.Name + "_Orig",
                BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }

        public static MethodBase GetOriginalMethodFromStackframe(System.Diagnostics.StackFrame frame)
        {
            MethodBase method = frame == null ? null : frame.GetMethod();
            return method == null ? null : GetOriginalMethod(method as MethodInfo);
        }
    }

    /// <summary>
    /// Reads the [HarmonyPatch] annotations of one class and registers the methods
    /// annotated as prefix/postfix/transpiler/finalizer. This mirrors what Harmony's
    /// PatchClassProcessor does at runtime, without touching any IL.
    /// </summary>
    public class PatchClassProcessor
    {
        private readonly Harmony instance;
        private readonly Type containerType;

        public PatchClassProcessor(Harmony instance, Type type)
        {
            this.instance = instance;
            containerType = type;
        }

        public List<MethodInfo> Patch()
        {
            List<MethodInfo> patched = new List<MethodInfo>();
            if (containerType == null || instance == null)
            {
                return patched;
            }
            HarmonyMethod classInfo = ReadInfo(containerType.GetCustomAttributes(typeof(HarmonyPatch), true));
            MethodInfo prepare = FindMarked(typeof(HarmonyPrepare));
            MethodInfo cleanup = FindMarked(typeof(HarmonyCleanup));
            List<MethodBase> targets = ResolveTargets(classInfo);
            if (targets.Count == 0)
            {
                return patched;
            }
            bool ready = true;
            if (prepare != null)
            {
                object value = prepare.Invoke(null, BuildPrepareArgs(prepare, targets[0]));
                ready = !(value is bool) || (bool)value;
            }
            if (!ready)
            {
                return patched;
            }
            for (int t = 0; t < targets.Count; t++)
            {
                MethodBase target = targets[t];
                try
                {
                    RegisterOne(target, typeof(HarmonyPrefix), HarmonyPatchType.Prefix);
                    RegisterOne(target, typeof(HarmonyPostfix), HarmonyPatchType.Postfix);
                    RegisterOne(target, typeof(HarmonyTranspiler), HarmonyPatchType.Transpiler);
                    RegisterOne(target, typeof(HarmonyFinalizer), HarmonyPatchType.Finalizer);
                    patched.Add(target as MethodInfo);
                }
                catch (Exception error)
                {
                    if (cleanup != null)
                    {
                        cleanup.Invoke(null, BuildCleanupArgs(cleanup, target, error));
                    }
                    else
                    {
                        throw;
                    }
                }
            }
            return patched;
        }

        /// <summary>
        /// Name Harmony falls back to when a patch method carries no marker attribute.
        /// </summary>
        /// <remarks>
        /// None of the fourteen mods annotate their patch methods: all 173 of them are
        /// named Prefix/Postfix/Finalizer/Transpiler and rely on Harmony's convention,
        /// so matching only the attributes registered nothing at all.
        /// </remarks>
        private static string ConventionalName(HarmonyPatchType type)
        {
            switch (type)
            {
                case HarmonyPatchType.Prefix:
                    return "Prefix";
                case HarmonyPatchType.Postfix:
                    return "Postfix";
                case HarmonyPatchType.Transpiler:
                    return "Transpiler";
                case HarmonyPatchType.Finalizer:
                    return "Finalizer";
                default:
                    return null;
            }
        }

        private void RegisterOne(MethodBase target, Type marker, HarmonyPatchType type)
        {
            string conventional = ConventionalName(type);
            for (Type scope = containerType; scope != null && scope != typeof(object); scope = scope.BaseType)
            {
                MethodInfo[] methods = scope.GetMethods(BindingFlags.Static | BindingFlags.Instance |
                                                        BindingFlags.Public | BindingFlags.NonPublic |
                                                        BindingFlags.DeclaredOnly);
                for (int i = 0; i < methods.Length; i++)
                {
                    if (methods[i].GetCustomAttributes(marker, true).Length == 0 &&
                        (conventional == null || methods[i].Name != conventional))
                    {
                        continue;
                    }
                    HarmonyMethod info = ReadInfo(methods[i].GetCustomAttributes(typeof(HarmonyAttribute), true));
                    HarmonyRegistry.Add(target, new Patch
                    {
                        PatchMethod = methods[i],
                        priority = info.priority >= 0 ? info.priority : 400,
                        owner = instance.Id,
                        patchType = type,
                        before = info.before,
                        after = info.after
                    });
                }
            }
        }

        private MethodInfo FindMarked(Type marker)
        {
            MethodInfo[] methods = containerType.GetMethods(BindingFlags.Static | BindingFlags.Instance |
                                                            BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].GetCustomAttributes(marker, true).Length != 0)
                {
                    return methods[i];
                }
            }
            return null;
        }

        private List<MethodBase> ResolveTargets(HarmonyMethod classInfo)
        {
            List<MethodBase> targets = new List<MethodBase>();
            MethodInfo many = FindMarked(typeof(HarmonyTargetMethods));
            if (many != null)
            {
                IEnumerable<MethodBase> produced = many.Invoke(null, null) as IEnumerable<MethodBase>;
                if (produced != null)
                {
                    targets.AddRange(produced.Where(delegate (MethodBase m) { return m != null; }));
                }
                return targets;
            }
            MethodInfo one = FindMarked(typeof(HarmonyTargetMethod));
            if (one != null)
            {
                MethodBase single = one.Invoke(null, null) as MethodBase;
                if (single != null)
                {
                    targets.Add(single);
                }
                return targets;
            }
            if (classInfo.declaringType == null)
            {
                return targets;
            }
            MethodInfo[] all = classInfo.declaringType.GetMethods(BindingFlags.Static | BindingFlags.Instance |
                                                                  BindingFlags.Public | BindingFlags.NonPublic);
            // [HarmonyPatch(typeof(T), "M", new Type[]{...})] names one exact overload.
            // Without this filter the patch also landed on same-named overloads of other
            // arities, which is how BargainTooltipWidthPatch ended up resizing the tooltip
            // from the one-argument SetAndShowTooltip as well.
            Type[] wanted = classInfo.argumentTypes;
            for (int i = 0; i < all.Length; i++)
            {
                if (classInfo.methodName != null && all[i].Name != classInfo.methodName)
                {
                    continue;
                }
                if (wanted != null && wanted.Length > 0 &&
                    !HarmonyInvoker.MatchesSignature(all[i].GetParameters(), wanted))
                {
                    continue;
                }
                targets.Add(all[i]);
            }
            return targets;
        }

        private static object[] BuildPrepareArgs(MethodInfo prepare, MethodBase target)
        {
            ParameterInfo[] parameters = prepare.GetParameters();
            object[] args = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                args[i] = HarmonyInvoker.DefaultValue(parameters[i].ParameterType, target, null);
            }
            return args;
        }

        private static object[] BuildCleanupArgs(MethodInfo cleanup, MethodBase target, Exception error)
        {
            ParameterInfo[] parameters = cleanup.GetParameters();
            object[] args = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                Type type = parameters[i].ParameterType;
                if (type == typeof(Exception) || type.IsAssignableFrom(typeof(Exception)))
                {
                    args[i] = error;
                }
                else
                {
                    args[i] = HarmonyInvoker.DefaultValue(type, target, null);
                }
            }
            return args;
        }

        private static HarmonyMethod ReadInfo(object[] attributes)
        {
            HarmonyMethod merged = null;
            for (int i = 0; i < attributes.Length; i++)
            {
                HarmonyAttribute attribute = attributes[i] as HarmonyAttribute;
                if (attribute != null)
                {
                    merged = HarmonyMethod.Merge(merged, attribute.info);
                }
            }
            return merged ?? new HarmonyMethod();
        }
    }

    /// <summary>
    /// Runs the patches registered for one original method. The generated wrappers
    /// call Run around the renamed original; Harmony's injection rules are applied
    /// here so the patch methods themselves stay source-identical.
    /// </summary>
    /// <summary>
    /// Resolves the renamed original body behind a generated wrapper. Wrappers keep
    /// the public name, so every lookup goes through "&lt;Name&gt;_Orig" plus the
    /// parameter count to stay unambiguous when the original was overloaded.
    /// </summary>
    public static class HarmonyOriginals
    {
        /// <summary>
        /// Cache for <see cref="Resolve"/>, keyed by declaring type and lookup name.
        /// </summary>
        /// <remarks>
        /// Wrapped targets include per-frame methods (CustomUIManager.Update,
        /// StoreUIManager.Update, EmporiumEntry.Update), so resolving through
        /// GetMethods on every call would allocate a MethodInfo array every frame and
        /// turn a cheap virtual call into a garbage generator. The answer cannot change
        /// after startup, so it is computed once per name and kept.
        /// </remarks>
        private static readonly Dictionary<string, MethodBase> resolveCache =
            new Dictionary<string, MethodBase>(StringComparer.Ordinal);

        /// <summary>
        /// MethodBase that patch registration and dispatch both key on.
        /// </summary>
        /// <remarks>
        /// A baked target keeps its original name and its old body moves to
        /// <c>Name_Orig</c>, so the wrapper is what a patch class resolves through
        /// <c>AccessTools.Method(typeof(T), "Name")</c>. Registration therefore
        /// stores the wrapper, and the wrapper has to hand the invoker that same
        /// MethodBase or nothing would ever match. Property accessors are looked up
        /// by their property name, which compiles to <c>get_X</c>/<c>set_X</c>.
        /// </remarks>
        public static MethodBase Resolve(Type declaring, string name, int parameterCount)
        {
            return Resolve(declaring, name, parameterCount, null);
        }

        /// <summary>
        /// Same as above, but disambiguates same-arity overloads by parameter types.
        /// </summary>
        /// <remarks>
        /// PlayerStore.TryAddDirectSellingItemToTable has two five-parameter overloads
        /// (first argument string vs GameItem). Keying only on name and arity made both
        /// wrappers resolve to whichever overload GetMethods happened to list first, so
        /// the other overload dispatched into a patch registered for the wrong shape and
        /// its (GameItem)__args[0] cast threw. Passing the declared parameter types
        /// pins each wrapper to its own body.
        /// </remarks>
        public static MethodBase Resolve(Type declaring, string name, int parameterCount,
                                         Type[] parameterTypes)
        {
            if (declaring == null)
            {
                return null;
            }
            string key = declaring.FullName + "|" + name + "|" + parameterCount;
            if (parameterTypes != null && parameterTypes.Length > 0)
            {
                for (int i = 0; i < parameterTypes.Length; i++)
                {
                    key = key + "|" + (parameterTypes[i] != null ? parameterTypes[i].FullName : "?");
                }
            }
            MethodBase cached;
            if (resolveCache.TryGetValue(key, out cached))
            {
                return cached;
            }
            MethodInfo[] methods = declaring.GetMethods(BindingFlags.Instance | BindingFlags.Static |
                                                       BindingFlags.Public | BindingFlags.NonPublic |
                                                       BindingFlags.DeclaredOnly);
            string[] candidates = { name, "get_" + name, "set_" + name };
            for (int c = 0; c < candidates.Length; c++)
            {
                for (int i = 0; i < methods.Length; i++)
                {
                    if (methods[i].Name != candidates[c] ||
                        methods[i].GetParameters().Length != parameterCount)
                    {
                        continue;
                    }
                    if (!Accepts(methods[i].GetParameters(), parameterTypes))
                    {
                        continue;
                    }
                    resolveCache[key] = methods[i];
                    return methods[i];
                }
            }
            resolveCache[key] = null;
            return null;
        }

        /// <summary>True when every declared parameter matches the wanted type.</summary>
        private static bool Accepts(ParameterInfo[] actual, Type[] wanted)
        {
            if (wanted == null || wanted.Length == 0)
            {
                return true;
            }
            if (actual.Length != wanted.Length)
            {
                return false;
            }
            for (int i = 0; i < actual.Length; i++)
            {
                if (wanted[i] != null && actual[i].ParameterType != wanted[i])
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>Original body behind a baked target, used by reverse patches.</summary>
        public static MethodBase ResolveOriginal(Type declaring, string name, int parameterCount)
        {
            if (declaring == null)
            {
                return null;
            }
            MethodInfo[] methods = declaring.GetMethods(BindingFlags.Instance | BindingFlags.Static |
                                                       BindingFlags.Public | BindingFlags.NonPublic |
                                                       BindingFlags.DeclaredOnly);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name == name + "_Orig" &&
                    methods[i].GetParameters().Length == parameterCount)
                {
                    return methods[i];
                }
            }
            return null;
        }
    }

    public static class HarmonyInvoker
    {
        // Reflection answers that never change, kept so a per-frame patched method
        // does not re-derive them on every call.
        private static readonly Dictionary<MethodBase, ParameterInfo[]> parameters =
            new Dictionary<MethodBase, ParameterInfo[]>();
        private static readonly Dictionary<string, FieldInfo> fields =
            new Dictionary<string, FieldInfo>(StringComparer.Ordinal);

        public static object DefaultValue(Type type, MethodBase original, object instance)
        {
            if (type == typeof(MethodBase))
            {
                return original;
            }
            if (type == typeof(bool))
            {
                return true;
            }
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }

        /// <summary>True when a method's parameters match the types a patch named.</summary>
        public static bool MatchesSignature(ParameterInfo[] actual, Type[] wanted)
        {
            if (wanted == null || wanted.Length == 0)
            {
                return true;
            }
            if (actual.Length != wanted.Length)
            {
                return false;
            }
            for (int i = 0; i < actual.Length; i++)
            {
                if (wanted[i] != null && actual[i].ParameterType != wanted[i])
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Runs every prefix for <paramref name="original"/>. Returns false when a
        /// prefix asked to skip the original body.
        /// </summary>
        public static bool RunPrefixes(MethodBase original, object instance, object[] args,
                                       ref object result, bool hasResult, ref object state)
        {
            Patches patches = HarmonyRegistry.Get(original);
            if (patches == null || patches.Prefixes.Count == 0)
            {
                return true;
            }
            bool runOriginal = true;
            for (int i = 0; i < patches.Prefixes.Count; i++)
            {
                object value = Invoke(patches.Prefixes[i], original, instance, args,
                                      ref result, hasResult, ref state, null, runOriginal);
                if (patches.Prefixes[i].PatchMethod.ReturnType == typeof(bool) && value is bool)
                {
                    runOriginal = (bool)value;
                }
            }
            return runOriginal;
        }

        public static void RunPostfixes(MethodBase original, object instance, object[] args,
                                        ref object result, bool hasResult, ref object state)
        {
            Patches patches = HarmonyRegistry.Get(original);
            if (patches == null || patches.Postfixes.Count == 0)
            {
                return;
            }
            // Postfixes run in the reverse order of their priority: the lowest
            // priority is closest to the original body.
            for (int i = patches.Postfixes.Count - 1; i >= 0; i--)
            {
                Invoke(patches.Postfixes[i], original, instance, args,
                       ref result, hasResult, ref state, null, false);
            }
        }

        public static void RunFinalizers(MethodBase original, object instance, object[] args,
                                         ref object result, bool hasResult, ref object state, Exception error)
        {
            Patches patches = HarmonyRegistry.Get(original);
            if (patches == null || patches.Finalizers.Count == 0)
            {
                return;
            }
            for (int i = 0; i < patches.Finalizers.Count; i++)
            {
                Invoke(patches.Finalizers[i], original, instance, args,
                       ref result, hasResult, ref state, error, false);
            }
        }

        private static object Invoke(Patch patch, MethodBase original, object instance, object[] args,
                                     ref object result, bool hasResult, ref object state,
                                     Exception error, bool runOriginal)
        {
            MethodInfo method = patch.PatchMethod;
            if (method == null)
            {
                return null;
            }
            ParameterInfo[] signature = ParametersOf(method);
            object[] values = new object[signature.Length];
            List<int> byRef = null;
            for (int i = 0; i < signature.Length; i++)
            {
                ParameterInfo parameter = signature[i];
                string name = parameter.Name ?? string.Empty;
                if (name == "__instance")
                {
                    values[i] = instance;
                }
                else if (name == "__result")
                {
                    values[i] = result;
                    if (parameter.ParameterType.IsByRef)
                    {
                        (byRef ?? (byRef = new List<int>())).Add(i);
                    }
                }
                else if (name == "__state")
                {
                    object slot = StateSlot(ref state, patch);
                    if (slot == null)
                    {
                        // A value-typed state arrives unboxed and reflection refuses a
                        // null for it, so hand it the type's default until the prefix
                        // writes the real one.
                        Type stateType = parameter.ParameterType;
                        if (stateType.IsByRef)
                        {
                            stateType = stateType.GetElementType();
                        }
                        if (stateType.IsValueType)
                        {
                            slot = Activator.CreateInstance(stateType);
                        }
                    }
                    values[i] = slot;
                    if (parameter.ParameterType.IsByRef)
                    {
                        (byRef ?? (byRef = new List<int>())).Add(i);
                    }
                }
                else if (name == "__args")
                {
                    values[i] = args;
                }
                else if (name == "__originalMethod")
                {
                    values[i] = original;
                }
                else if (name == "__runOriginal")
                {
                    values[i] = runOriginal;
                }
                else if (name == "__exception")
                {
                    values[i] = error;
                }
                else if (name.StartsWith("___", StringComparison.Ordinal))
                {
                    values[i] = ReadField(instance, name.Substring(3), parameter.ParameterType);
                    if (parameter.ParameterType.IsByRef)
                    {
                        (byRef ?? (byRef = new List<int>())).Add(i);
                    }
                }
                else if (name.Length > 2 && name[0] == '_' && name[1] == '_'
                         && int.TryParse(name.Substring(2), out int index))
                {
                    values[i] = args != null && index < args.Length ? args[index] : null;
                    if (parameter.ParameterType.IsByRef)
                    {
                        (byRef ?? (byRef = new List<int>())).Add(i);
                    }
                }
                else
                {
                    values[i] = PositionalArgument(original, args, name, i);
                    if (parameter.ParameterType.IsByRef)
                    {
                        (byRef ?? (byRef = new List<int>())).Add(i);
                    }
                }
            }
            object target = method.IsStatic ? null : patch;
            object returned;
            try
            {
                returned = method.Invoke(target, values);
            }
            catch (TargetInvocationException wrapper)
            {
                throw wrapper.InnerException ?? wrapper;
            }
            if (byRef != null)
            {
                for (int i = 0; i < byRef.Count; i++)
                {
                    int index = byRef[i];
                    string name = signature[index].Name ?? string.Empty;
                    if (name == "__result")
                    {
                        result = values[index];
                    }
                    else if (name == "__state")
                    {
                        StoreState(ref state, patch, values[index]);
                    }
                    else if (name.StartsWith("___", StringComparison.Ordinal))
                    {
                        WriteField(instance, name.Substring(3), values[index]);
                    }
                    else if (args != null && int.TryParse(name.Substring(2), out int argIndex)
                             && argIndex < args.Length)
                    {
                        args[argIndex] = values[index];
                    }
                }
            }
            return returned;
        }

        /// <summary>Read the calling patch's own <c>__state</c> slot.</summary>
        /// <remarks>
        /// Harmony gives every patch class its own state box, and several of them
        /// legitimately target the same method: ItemMouseDragHandler.EndDrag carries
        /// four state-using patches (FixedPlacementDrop, PageRouteSingleDrop,
        /// PostInsertSingleGesture, SmartInsertSingleDrop) behind independent
        /// CompatFeature gates, so all four can be live at once. A single shared
        /// object would make each one read the previous one's value.
        /// </remarks>
        private static object StateSlot(ref object state, Patch patch)
        {
            Dictionary<string, object> box = state as Dictionary<string, object>;
            if (box == null)
            {
                return null;
            }
            object value;
            return box.TryGetValue(StateKey(patch), out value) ? value : null;
        }

        private static void StoreState(ref object state, Patch patch, object value)
        {
            Dictionary<string, object> box = state as Dictionary<string, object>;
            if (box == null)
            {
                box = new Dictionary<string, object>();
                state = box;
            }
            box[StateKey(patch)] = value;
        }

        /// <summary>Key under which one patch class keeps its <c>__state</c>.</summary>
        /// <remarks>
        /// Harmony boxes state per patch class, not per patch method: a class declares
        /// <c>Prefix(..., out Foo __state)</c> and <c>Postfix(..., Foo __state)</c> as
        /// two different methods that must see the same box. Keying on the patch method
        /// made every postfix read an empty slot.
        /// </remarks>
        private static string StateKey(Patch patch)
        {
            Type owner = patch.PatchMethod != null ? patch.PatchMethod.DeclaringType : null;
            return (owner != null ? owner.FullName : string.Empty) + "|" + patch.owner;
        }

        private static object PositionalArgument(MethodBase original, object[] args, string name, int fallback)
        {
            if (original != null && args != null)
            {
                ParameterInfo[] target = ParametersOf(original);
                for (int i = 0; i < target.Length && i < args.Length; i++)
                {
                    if (target[i].Name == name)
                    {
                        return args[i];
                    }
                }
                if (fallback < args.Length)
                {
                    return args[fallback];
                }
            }
            return null;
        }

        /// <summary>Parameter metadata, cached because it is read on every patched call.</summary>
        /// <remarks>
        /// A patched Update runs once per frame with dozens of patches attached, so
        /// asking the runtime for the same ParameterInfo array every time is pure
        /// overhead. The answer never changes after the method is loaded.
        /// </remarks>
        private static ParameterInfo[] ParametersOf(MethodBase method)
        {
            ParameterInfo[] cached;
            if (parameters.TryGetValue(method, out cached))
            {
                return cached;
            }
            cached = method.GetParameters();
            parameters[method] = cached;
            return cached;
        }

        private static object ReadField(object instance, string name, Type type)
        {
            if (instance == null)
            {
                return null;
            }
            FieldInfo field = FindField(instance.GetType(), name);
            return field == null ? null : field.GetValue(field.IsStatic ? null : instance);
        }

        private static void WriteField(object instance, string name, object value)
        {
            if (instance == null)
            {
                return;
            }
            FieldInfo field = FindField(instance.GetType(), name);
            if (field != null)
            {
                field.SetValue(field.IsStatic ? null : instance, value);
            }
        }

        /// <summary>Field lookup walking up the base chain, cached per type and name.</summary>
        /// <remarks>
        /// ___field injection resolves a field by name for every patched call. The
        /// walk itself is short but GetField is not free, and the same handful of
        /// names (lastItem, currentRemove, selectedItems) repeat on every drag frame.
        /// </remarks>
        private static FieldInfo FindField(Type type, string name)
        {
            string key = type.FullName + "|" + name;
            FieldInfo cached;
            if (fields.TryGetValue(key, out cached))
            {
                return cached;
            }
            for (Type scope = type; scope != null; scope = scope.BaseType)
            {
                FieldInfo field = scope.GetField(name, BindingFlags.Instance | BindingFlags.Static |
                                                       BindingFlags.Public | BindingFlags.NonPublic |
                                                       BindingFlags.DeclaredOnly);
                if (field != null)
                {
                    fields[key] = field;
                    return field;
                }
            }
            fields[key] = null;
            return null;
        }
    }

    public static class AccessTools
    {
        private const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic |
                                          BindingFlags.Instance | BindingFlags.Static |
                                          BindingFlags.DeclaredOnly;

        public static MethodInfo Method(Type type, string name, Type[] parameters = null, Type[] generics = null)
        {
            if (type == null)
            {
                return null;
            }
            for (Type scope = type; scope != null; scope = scope.BaseType)
            {
                MethodInfo[] methods = scope.GetMethods(All);
                for (int i = 0; i < methods.Length; i++)
                {
                    if (methods[i].Name == name && Matches(methods[i].GetParameters(), parameters))
                    {
                        return methods[i];
                    }
                }
            }
            return null;
        }

        public static MethodInfo DeclaredMethod(Type type, string name, Type[] parameters = null, Type[] generics = null)
        {
            if (type == null)
            {
                return null;
            }
            MethodInfo[] methods = type.GetMethods(All);
            for (int i = 0; i < methods.Length; i++)
            {
                if (methods[i].Name == name && Matches(methods[i].GetParameters(), parameters))
                {
                    return methods[i];
                }
            }
            return null;
        }

        public static MethodInfo Method(string typeColonMethodName, Type[] parameters = null, Type[] generics = null)
        {
            if (string.IsNullOrEmpty(typeColonMethodName))
            {
                return null;
            }
            int split = typeColonMethodName.IndexOf(':');
            if (split < 0)
            {
                return null;
            }
            Type owner = FindType(typeColonMethodName.Substring(0, split));
            return owner == null ? null : Method(owner, typeColonMethodName.Substring(split + 1), parameters, generics);
        }

        public static ConstructorInfo Constructor(Type type, Type[] parameters = null)
        {
            return type == null ? null : type.GetConstructor(All, null, parameters ?? System.Type.EmptyTypes, null);
        }

        public static FieldInfo Field(Type type, string name)
        {
            if (type == null)
            {
                return null;
            }
            for (Type scope = type; scope != null; scope = scope.BaseType)
            {
                FieldInfo field = scope.GetField(name, All);
                if (field != null)
                {
                    return field;
                }
            }
            return null;
        }

        public static FieldInfo DeclaredField(Type type, string name)
        {
            return type == null ? null : type.GetField(name, All);
        }

        public static PropertyInfo Property(Type type, string name)
        {
            if (type == null)
            {
                return null;
            }
            for (Type scope = type; scope != null; scope = scope.BaseType)
            {
                PropertyInfo property = scope.GetProperty(name, All);
                if (property != null)
                {
                    return property;
                }
            }
            return null;
        }

        public static MethodInfo PropertyGetter(Type type, string name)
        {
            PropertyInfo property = Property(type, name);
            return property == null ? null : property.GetGetMethod(true);
        }

        public static MethodInfo PropertySetter(Type type, string name)
        {
            PropertyInfo property = Property(type, name);
            return property == null ? null : property.GetSetMethod(true);
        }

        public static MethodInfo DeclaredPropertyGetter(Type type, string name)
        {
            if (type == null)
            {
                return null;
            }
            PropertyInfo property = type.GetProperty(name, All);
            return property == null ? null : property.GetGetMethod(true);
        }

        public static Type Type(string name)
        {
            return FindType(name);
        }

        public static Type FindType(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            System.Type direct = System.Type.GetType(name);
            if (direct != null)
            {
                return direct;
            }
            Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
            for (int i = 0; i < assemblies.Length; i++)
            {
                Type found = assemblies[i].GetType(name);
                if (found != null)
                {
                    return found;
                }
            }
            return null;
        }

        public static T GetFieldValue<T>(object instance, string name)
        {
            FieldInfo field = Field(instance == null ? null : instance.GetType(), name);
            return field == null ? default(T) : (T)field.GetValue(field.IsStatic ? null : instance);
        }

        public static void SetFieldValue(object instance, string name, object value)
        {
            FieldInfo field = Field(instance == null ? null : instance.GetType(), name);
            if (field != null)
            {
                field.SetValue(field.IsStatic ? null : instance, value);
            }
        }

        private static bool Matches(ParameterInfo[] actual, Type[] wanted)
        {
            if (wanted == null)
            {
                return true;
            }
            if (actual.Length != wanted.Length)
            {
                return false;
            }
            for (int i = 0; i < actual.Length; i++)
            {
                if (actual[i].ParameterType != wanted[i])
                {
                    return false;
                }
            }
            return true;
        }
    }
}
