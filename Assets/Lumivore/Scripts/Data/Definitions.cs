using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lumivore
{
    public enum BrainKind { School, Wander, Skittish, Hunter, Lancer, Ambush, Puffer, Venom, Jelly }
    public enum ObjectiveKind { ReachStage, EatSpecies, BloomCount, Score, DevourApex, Chain, Survive }
    /// <summary>A twist on one dive: the sea itself behaves differently.</summary>
    public enum Tide { Calm, Current, Murk, Shoal, Hunted, Thin, Cold, Drift, Giants }
    public enum MutationId { QuickFins, Lantern, WideMaw, IronJaw, Surge, Stagger, SecondLight, ThickScales, Hunger, LongBloom, PearlSense, Echo, Renewal, Flash }

    [Serializable] public struct SpawnEntry
    {
        public SpeciesDef species;
        [Tooltip("First and last player stage (0-4) at which this entry is alive.")] public int fromStage, toStage;
        public int count, group;
        public float sizeScale;
    }

    [Serializable] public struct PropRef
    {
        public Texture2D texture;
        public Vector2 size;
        [Tooltip("How strongly bright, saturated pixels emit.")] public float glow;
        public float sway;
    }

    [Serializable] public struct SkinDef { public string name; [Tooltip("Target hue in degrees, or -1 to keep the natural one.")] public float hue; public float saturation, value; public Color glow; public int price; [Tooltip("Earned at this level instead of bought; 0 for none.")] public int level; [Tooltip("Degrees a second the colour wanders.")] public float spin; }
}
