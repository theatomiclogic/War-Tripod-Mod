using System.Collections.Generic;
using System.Linq;
using Rocket.API;
using Rocket.Unturned.Chat;
using Rocket.Unturned.Player;
using SDG.Unturned;
using UnityEngine;

namespace WarTripod
{
    public class CommandTripod : IRocketCommand
    {
        public AllowedCaller AllowedCaller { get { return AllowedCaller.Both; } }
        public string Name { get { return "tripod"; } }
        public string Help { get { return "War Tripod: spawn, pilot, invasion, horn, status, clear"; } }
        public string Syntax { get { return "<spawn|pilot|invasion|horn|status|clear> [number]"; } }
        public List<string> Aliases { get { return new List<string> { "wartripod" }; } }
        public List<string> Permissions { get { return new List<string> { "tripod" }; } }

        public void Execute(IRocketPlayer caller, string[] a)
        {
            var P = TripodPlugin.Instance; if (P == null) return; System.Action<string, object[]> say = (k, o) => UnturnedChat.Say(caller, P.Translate(k, o), Color.yellow); var none = new object[0]; string what = a.Length > 0 ? a[0].ToLowerInvariant() : "help"; var u = caller as UnturnedPlayer;
            if (!new[] { "spawn", "pilot", "invasion", "horn", "status", "clear" }.Contains(what)) { say("help", none); return; } if (!(caller is ConsolePlayer) && !caller.HasPermission("tripod." + what)) { say("no_permission", none); return; }
            switch (what)
            {
                case "spawn": case "pilot":
                    if (u == null) { say("in_game", none); return; } RaycastHit h; var eye = u.Player.look.aim; if (!Physics.Raycast(eye.position, eye.forward, out h, 400, Game.Floor, QueryTriggerInteraction.Ignore)) { say("no_ground", none); return; }
                    if (what == "spawn") { if (P.Spawn(h.point)) say("spawned", none); else say("too_many", new object[] { P.Conf.MaxTripods }); }
                    else { VehicleManager.spawnLockedVehicleForPlayerV2(Game.PilotId, h.point + Vector3.up, Quaternion.Euler(0, u.Player.transform.eulerAngles.y, 0), u.Player); say("spawned_pilot", none); } break;
                case "invasion": int n; if (a.Length < 2 || !int.TryParse(a[1], out n)) n = P.Conf.InvasionTripods; say("invasion", new object[] { P.Invade(Mathf.Clamp(n, 1, 20)) }); break;
                case "horn": foreach (var m in Machine.All) if (m.Alive && m.Ready) Game.Horn(m.A); say("horn", none); break;
                case "status": if (P.Count == 0) say("none", none); foreach (var m in Machine.All.Where(q => q.Alive)) say("status", new object[] { P.Place(m.transform.position), m.Doing, m.Up ? Mathf.RoundToInt(m.Power) + "/" + P.Conf.ShieldPower : P.Translate("down"), m.A.GetHealth(), m.Held.Count(q => q != null) }); break;
                case "clear": int ai = 0, cars = 0; foreach (var m in Machine.All.ToArray()) if (m.Alive) { m.Remove(); ai++; } foreach (var v in VehicleManager.vehicles.ToArray()) if (v != null && v.asset != null && v.asset.GUID == Game.PilotGuid && v.passengers.All(s => s.player == null)) { VehicleManager.askVehicleDestroy(v); cars++; } say("cleared", new object[] { ai, cars }); break;
            }
        }
    }
}
