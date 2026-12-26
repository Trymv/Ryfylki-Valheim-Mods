using System.Linq;
using UnityEngine;

namespace RyfylkiCreative.Pages
{
    /// <summary>A field for a whole number. It may be empty while the player writes.</summary>
    internal sealed class NumberField
    {
        private const int MostDigits = 5;

        private readonly int _smallest;
        private string _text;

        public NumberField(int startValue, int smallest)
        {
            _text = startValue.ToString();
            _smallest = smallest;
        }

        public void Draw(Rect area) => _text = new string(GUI.TextField(area, _text, MostDigits, MenuStyle.Field).Where(char.IsDigit).ToArray());

        public int Read(int largest) => Mathf.Clamp(int.TryParse(_text, out int number) ? number : _smallest, _smallest, largest);
    }
}
