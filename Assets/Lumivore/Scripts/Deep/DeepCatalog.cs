using System;
using UnityEngine;

namespace Lumivore
{
    public enum DeepWay { School, Drift, Hover, Orbit, Lurk, Crawl, Hunt, Pass, Stand, Glide }

    [Serializable] public sealed class DeepSpecies
    {
        public string id, name, depth; [TextArea] public string fact; public Mesh mesh; public Material material; public DeepWay way; [Tooltip("0 the sea above, 1 the trench")] public int zone;
        [Tooltip("Size in units; the model is about one to ten units long.")] public float scale = 1, length = 1; public Color lamp; public float lampRadius; public Vector3 lampAt; public float speed = 2; [Tooltip("How a hovering animal holds itself: weight of its own movement, then of straight up")] public Vector2 pose = new(-1, -.35f);
    }
    [Serializable] public sealed class DeepProp { public string id; public Mesh mesh; public Material material; }
    /// <summary>One of the visitors: a body with thirteen bones, in the submarine's own space.</summary>
    [Serializable] public sealed class DeepCrew { public string id; public Mesh mesh; public Material material; public Vector3[] p, d, u; }
    /// <summary>One carved place: its rock, the volume that makes the rock solid, and what grows there.</summary>
    [Serializable] public sealed class DeepPlace { public Mesh[] terrain; public Material rock; public TextAsset field, layout; public AudioClip music; }

    /// <summary>Everything The Deep needs, built by ProjectBuilder from the Blender exports.</summary>
    public sealed class DeepCatalog : ScriptableObject
    {
        public DeepSpecies[] species; public DeepProp[] props; public DeepPlace[] places; public Material wood, iron, sky, snow, smoke, spark, glint, swarm, atlasFish; public Mesh wreck, wreckIron, whaleFall, rising; public Mesh ironShip, ironChain, subHull, subScrew, subPane; public Material rust, chain, subSkin, screwSkin, pane, beam; public DeepCrew[] crew; public Material bone; public AudioClip chase; public AudioClip[] sfx; public Texture2D caustics; public Sprite pulse, camera, swap, page, trash, check;
        public DeepSpecies Get(string id) => Array.Find(species, s => s.id == id); public DeepProp Prop(string id) => Array.Find(props, p => p.id == id);
    }
}
