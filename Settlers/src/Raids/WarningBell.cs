using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Common;
using RyfylkiSettlers.Logic;
using UnityEngine;

namespace RyfylkiSettlers.Raids
{
    /// <summary>Rings when the scout sees a raid, and again when it begins. Heard in the whole town.</summary>
    internal sealed class WarningBell : MonoBehaviour, Hoverable, Interactable
    {
        public const string Title = "Warning Bell";

        /// <summary>The part that swings, around its own top.</summary>
        public const string SwingName = "Swing";

        private const float SecondsBetweenStrokes = 0.9f;
        private const float SecondsOfStroke = 3f;
        private const float Frequency = 620f;
        private const float WidestSwing = 16f;
        private const float SecondsToRest = 2.5f;
        private const float FullVolumeDistance = 30f;
        private const float FarthestDistance = 250f;

        private static readonly List<WarningBell> s_all = new List<WarningBell>();
        private static AudioClip s_stroke;

        private ZNetView _view;
        private AudioSource _source;
        private Transform _swing;
        private float _nextStroke;
        private float _strength;
        private float _time;

        /// <summary>A bell in the hand of a player who builds does not count.</summary>
        public static bool IsIn(CommanderTable table) => s_all.Any(bell => bell._view != null && bell._view.IsValid() && table.Record.Area.Contains(bell.transform.position));

        public string GetHoverText()
        {
            CommanderTable table = Cities.At(transform.position);
            string problem = table == null ? "It only rings inside a town" : table.Record.HasScout ? "Rings when a raid is on the way" : "Needs the upgrade Scout";
            string call = table != null && table.Record.HasCallToArms ? DescribeCall(table) : string.Empty;
            return Localization.instance.Localize($"{Title}\n<size=80%>{problem}</size>{call}");
        }

        public string GetHoverName() => Title;

        public float GetHoverOffset() => 0f;

        /// <summary>Only with Shift, so nobody calls the town by mistake.</summary>
        public bool Interact(Humanoid user, bool hold, bool alt)
        {
            CommanderTable table = Cities.At(transform.position);
            if (hold || !alt || table == null || user != Player.m_localPlayer)
            {
                return false;
            }

            if (PrivateArea.CheckAccess(transform.position))
            {
                CallToArms.Start(Player.m_localPlayer, table);
            }

            return true;
        }

        public bool UseItem(Humanoid user, ItemDrop.ItemData item) => false;

        private static string DescribeCall(CommanderTable table)
        {
            string problem = CallToArms.Problem(table);
            string status = problem == null ? string.Empty : $"\n<size=80%>{problem}</size>";
            return $"\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] {CallToArms.Title}{status}";
        }

        private void OnDestroy() => s_all.Remove(this);

        private void Awake()
        {
            s_all.Add(this);
            _view = GetComponent<ZNetView>();
            _swing = Utils.FindChild(transform, SwingName);
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;
            _source.spatialBlend = 1f;
            _source.rolloffMode = AudioRolloffMode.Linear;
            _source.minDistance = FullVolumeDistance;
            _source.maxDistance = FarthestDistance;
            _source.dopplerLevel = 0f;
        }

        private void Update()
        {
            // The piece in the player's hand has no data.
            if (_view == null || !_view.IsValid())
            {
                return;
            }

            CommanderTable table = Cities.At(transform.position);
            bool isRinging = table != null && table.Record.HasScout && (RaidNews.IsBellRinging(table) || CallToArms.IsRinging(table));
            if (isRinging && Time.time >= _nextStroke)
            {
                _nextStroke = Time.time + SecondsBetweenStrokes;
                Strike();
            }

            Swing(isRinging);
        }

        private void Strike()
        {
            s_stroke = s_stroke != null ? s_stroke : ToneClip.Make("ryfylki bell", BellTone.Make(Frequency, SecondsOfStroke, ToneClip.SamplesEachSecond));
            _source.PlayOneShot(s_stroke, AudioMan.GetSFXVolume());
        }

        private void Swing(bool isRinging)
        {
            _strength = Mathf.MoveTowards(_strength, isRinging ? 1f : 0f, Time.deltaTime / SecondsToRest);
            if (_strength > 0f)
            {
                _time += Time.deltaTime;
                _swing.localRotation = Quaternion.Euler(Mathf.Sin(_time * Mathf.PI / SecondsBetweenStrokes) * WidestSwing * _strength, 0f, 0f);
            }
        }
    }
}
