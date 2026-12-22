using System;
using UnityEngine;

namespace Lumivore
{
    [Serializable] public sealed class MutationDef { public MutationId id; public string name, description; public bool epic; public int maxStacks = 3; }
    [Serializable] public sealed class MissionDef { public string id, text, stat; public int target, reward; }
}
