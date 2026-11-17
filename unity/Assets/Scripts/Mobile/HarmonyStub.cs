#if UNITY_IOS
// iOS 上不存在 JIT，Harmony 的运行时补丁机制无法工作；同时 0Harmony.dll 里的
// MonoMod.Core.Interop.CoreCLR/V60/RelativeFixupPointer.FIXUP_POINTER_INDIRECTION
// 是 IntPtr 常量字段，IL2CPP 无法为它生成元数据（构建期直接报
// "Cannot create a constant value for types of System.IntPtr"）。
//
// 因此 iOS 构建把 0Harmony.dll 从插件平台里排除（见 0Harmony.dll.meta 的 iPhone 项），
// 并在这里提供一个同命名空间的空壳，让 ModLoader / LoadedMod / ModScanner 的
// 调用点原样保留。ModLoader.Awake() 在 MPortSettings.SupportsMods 为假时已经早退，
// 这些成员在 iOS 上永远不会被真正调用。

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;

namespace HarmonyLib
{
    public class Patch
    {
        public MethodInfo PatchMethod;
    }

    public class Patches
    {
        public readonly List<Patch> Transpilers = new List<Patch>();
    }

    public class Harmony
    {
        private readonly string id;

        public Harmony(string id)
        {
            this.id = id ?? string.Empty;
        }

        public Harmony(MethodBase original)
        {
            this.id = original != null ? original.Name : string.Empty;
        }

        public string Id
        {
            get { return id; }
        }

        public void PatchAll()
        {
        }

        public void PatchAll(Assembly assembly)
        {
        }

        public IEnumerable<MethodBase> GetPatchedMethods()
        {
            return Array.Empty<MethodBase>();
        }

        public void UnpatchAll()
        {
        }

        public void UnpatchAll(string harmonyId)
        {
        }

        public void Unpatch(MethodBase original, MethodInfo patch)
        {
        }

        public static MethodBase GetOriginalMethod(MethodInfo replacement)
        {
            return null;
        }

        public static MethodBase GetOriginalMethodFromStackframe(StackFrame frame)
        {
            return null;
        }

        public static Patches GetPatchInfo(MethodBase method)
        {
            return null;
        }
    }
}
#endif
