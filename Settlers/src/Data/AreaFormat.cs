using RyfylkiSettlers.Logic;

namespace RyfylkiSettlers.Data
{
    internal static class AreaFormat
    {
        public static AreaRectangle Read(ZPackage package) => new AreaRectangle(package.ReadVector3(), package.ReadSingle(), package.ReadSingle(), package.ReadSingle());

        public static void Write(ZPackage package, AreaRectangle area)
        {
            package.Write(area.Center);
            package.Write(area.Width);
            package.Write(area.Length);
            package.Write(area.Yaw);
        }
    }
}
