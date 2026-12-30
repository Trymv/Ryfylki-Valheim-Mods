namespace RyfylkiQualityOfLife.Common
{
    /// <summary>What you see when you look at something that the use key turns on and off.</summary>
    internal static class SwitchText
    {
        public const string NeedsNoFuel = "It needs no fuel";

        public static string For(string name, bool isOn)
        {
            return Localization.instance.Localize($"{name} ({(isOn ? "On" : "Off")})\n[<color=yellow><b>$KEY_Use</b></color>] Turn {(isOn ? "off" : "on")}");
        }
    }
}
