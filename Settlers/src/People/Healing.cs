using System.Collections.Generic;
using System.Linq;
using RyfylkiSettlers.City;
using RyfylkiSettlers.Data;
using UnityEngine;

namespace RyfylkiSettlers.People
{
    /// <summary>A guard who runs to dead settlers and revives them, as long as no enemy is near.</summary>
    internal sealed class Healing
    {
        private const float SecondsToRevive = 5f;
        private const float SecondsBetweenLooks = 0.5f;
        private const float SecondsToForgetPatient = 30f;
        private const float LookAngle = 30f;

        /// <summary>All in metres.</summary>
        private const float ReachDistance = 1.8f;
        private const float DistanceOutsideTown = 25f;

        /// <summary>Around the healer and around the dead settler.</summary>
        private const float DangerDistance = 12f;

        private const string KneelAnimation = "emote_kneel";
        private const string EndOfPose = "emote_stop";

        private readonly Dictionary<SettlerBody, float> _ignoredUntil = new Dictionary<SettlerBody, float>();
        private SettlerBody _patient;
        private float _nextLook;
        private float _secondsOfWork;

        /// <summary>Whether somebody can be revived now. Then the healer does that also while others still fight.</summary>
        public bool HasPatient(SettlerMind mind)
        {
            if (mind.Settler.Style != GuardStyle.Healer || !mind.Table.Record.HasHealer || Attackers.OfSettler(mind.Body) != null)
            {
                Stop(mind);
                return false;
            }

            if (Time.time >= _nextLook || (_patient != null && !IsPatient(mind, _patient)))
            {
                _nextLook = Time.time + SecondsBetweenLooks;
                ChoosePatient(mind);
            }

            if (_patient == null)
            {
                Stop(mind);
            }

            return _patient != null;
        }

        /// <returns>False when there is nobody to revive.</returns>
        public bool TryHeal(SettlerMind mind, float dt)
        {
            if (!HasPatient(mind))
            {
                return false;
            }

            mind.LeaveHome();
            mind.Combat.PutWeaponsAway(mind);
            string name = _patient.GetHoverName();
            Vector3 place = _patient.transform.position;
            WalkResult result = mind.WalkTo(place, ReachDistance, true, dt, true);
            if (result == WalkResult.Arrived)
            {
                mind.Body.Status = $"Reviving {name}";
                Work(mind, place, dt);
                return true;
            }

            StopWork(mind);
            mind.Body.Status = $"Running to revive {name}";
            if (result == WalkResult.Stuck)
            {
                _ignoredUntil[_patient] = Time.time + SecondsToForgetPatient;
                Stop(mind);
            }

            return true;
        }

        private static bool IsDangerous(SettlerMind mind, Vector3 place)
        {
            return Character.GetAllCharacters().Any(character => !character.IsDead()
                && Vector3.Distance(character.transform.position, place) < DangerDistance
                && character.GetFaction() != Character.Faction.AnimalsVeg
                && character.GetFaction() != Character.Faction.TrainingDummy
                && BaseAI.IsEnemy(mind.Body, character));
        }

        private void Work(SettlerMind mind, Vector3 place, float dt)
        {
            mind.Stop();
            mind.Face(place + Vector3.up * 0.3f, LookAngle);
            if (_secondsOfWork <= 0f)
            {
                mind.Body.PlayAnimation(KneelAnimation);
            }

            _secondsOfWork += dt;
            if (_secondsOfWork >= SecondsToRevive)
            {
                _secondsOfWork = 0f;
                SettlerFate.ReviveOnTheSpot(mind.Table, _patient);
                Stop(mind);
            }
        }

        private void ChoosePatient(SettlerMind mind)
        {
            Vector3 own = mind.transform.position;
            SettlerBody before = _patient;
            SettlerBody chosen = IsDangerous(mind, own) ? null : SettlerBody.All
                .Where(body => IsPatient(mind, body) && !IsDangerous(mind, body.transform.position))
                .OrderBy(body => body == before ? 0 : 1)
                .ThenBy(body => Vector3.Distance(body.transform.position, own))
                .FirstOrDefault();
            if (chosen != before)
            {
                Stop(mind);
                _patient = chosen;
                mind.Body.Goal = chosen;
            }
        }

        /// <summary>Two healers never go to the same one.</summary>
        private bool IsPatient(SettlerMind mind, SettlerBody body)
        {
            return body != null
                && body.IsFallen
                && body.TableId == mind.Body.TableId
                && mind.Table.Record.Area.Contains(body.transform.position, DistanceOutsideTown)
                && mind.Table.Record.Find(body.SettlerId) != null
                && !(_ignoredUntil.TryGetValue(body, out float until) && Time.time < until)
                && !Footing.IsDeepWater(body.transform.position)
                && SettlerBody.All.All(other => other == mind.Body || other.Goal != body);
        }

        /// <summary>Gets up from the knees at once when something happens before the end.</summary>
        private void StopWork(SettlerMind mind)
        {
            if (_secondsOfWork > 0f)
            {
                _secondsOfWork = 0f;
                mind.Body.PlayAnimation(EndOfPose);
            }
        }

        private void Stop(SettlerMind mind)
        {
            StopWork(mind);
            if (!ReferenceEquals(_patient, null))
            {
                _patient = null;
                mind.Body.Goal = null;
            }
        }
    }
}
