#if SPT50
using System;
using Il2CppInterop.Runtime.InteropTypes;

#endif
namespace AutoIFF.Codebase
{
    internal static class GameObjects
    {
        internal static bool Same(object a, object b)
        {
#if SPT50
            return PointerOf(a) == PointerOf(b);
#else
            return ReferenceEquals(a, b);
#endif
        }
#if SPT50

        private static IntPtr PointerOf(object o) => o is IIl2CppObjectBase wrapper ? wrapper.Pointer : IntPtr.Zero;
#endif
    }
}
