using System.Collections.Generic;
using System.Linq;
using TypeO.Core;
using UnityEngine;

namespace TypeO
{
    /// <summary>A landing place of the royal airship. Find it first (like a flight point in World of Warcraft), then fly to every other place you have found.</summary>
    public sealed class FlightStop : Place
    {
        public string Id = "bridge"; /// <summary>Where the boat lies, and where the hero stands after the landing.</summary>
        public Transform Berth, Land; public static FlightStop Get(string id) => All.OfType<FlightStop>().FirstOrDefault(s => s.Id == id); float _look;
        public override string Prompt => Flight.Knows(Id) ? "fly with the royal airship" : "ask for a flight"; public override void Use() { Found(); Flight.Show(this); }
        void Found() { if (Flight.Knows(Id)) return; LootChest.Taken.Add("fly_" + Id); Juice.Quest(false); Sfx.Play("bell_station", transform.position, 0.7f, 1.2f); Hud.Toast($"Landing place found: {Flight.Of(Id).name}"); QuestBook.Event(ObjectiveKind.Reach, "fly_" + Id); }
        protected override void Update() { base.Update(); if (Time.time < _look) return; _look = Time.time + 0.5f; var pc = PlayerController.Instance; if (pc != null && !Title.Open && !Flight.On && Gap(pc.transform.position) < 4f) Found(); }
    }
}
