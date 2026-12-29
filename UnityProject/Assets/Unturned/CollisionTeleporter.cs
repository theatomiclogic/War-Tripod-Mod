// Editor-side stand-in for Unturned's own component of the same name: same namespace, class name and serialized fields, so a prefab built here resolves to the real one in the game.
using UnityEngine;
namespace SDG.Unturned { [AddComponentMenu("Unturned/Collision Teleporter")] public class CollisionTeleporter : MonoBehaviour { public Transform DestinationTransform; public Color GizmoColor = Color.blue; } }
