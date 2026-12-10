#if UNITY_EDITOR
using System;
using System.Linq;
using System.Reflection;
using Lumen.Core;
using Lumen.Runtime;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Lumen.Editor
{
    public static class OnlineInterfaceValidation
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static int checks, pages;
        [MenuItem("Numerion/Validate Cross-platform Room Interface")]
        public static void Run()
        {
            checks = pages = 0;
            var type = typeof(SimpleUiValidation).GetNestedType("Fixture", BindingFlags.NonPublic);
            var fixture = Activator.CreateInstance(type, true);
            try
            {
                var game = (LumenGame)type.GetField("Game").GetValue(fixture);
                var hud = (LumenHud)type.GetField("Hud").GetValue(fixture);
                var save = (GameSave)type.GetField("Save").GetValue(fixture);
                var online = game.gameObject.AddComponent<OnlineAcademyClient>(); online.BaseUrl = OnlineAcademyClient.LocalOrigin;
                typeof(LumenGame).GetProperty("Online").SetValue(game, online);
                typeof(OnlineAcademyClient).GetProperty("IdentityId").SetValue(online, "self");
                CompanionRules.ClaimStarter(save.Companions, "zlomko");
                foreach (var view in new[] { new Vector2(320,520), new Vector2(390,796), new Vector2(844,342), new Vector2(1280,720) })
                foreach (float scale in new[] { .85f, 1f, 1.2f })
                {
                    type.GetMethod("Viewport").Invoke(fixture, new object[] { view, scale, view.x < 1000 });
                    typeof(OnlineAcademyClient).GetProperty("Room").SetValue(online, null);
                    Clear(); hud.ShowMultiplayer(); Layout();
                    var code = Field("Kód miestnosti od kamaráta"); var address = Field("Adresa servera");
                    code.text = "ab3d45"; address.text = "http://127.0.0.1:4199";
                    Require(code.text == "AB3D45", "The real room field normalizes lowercase input.");
                    var join = Buttons().Single(b => Caption(b) == "Pripojiť sa kódom");
                    Require(join.interactable, "A complete room code can join when the client is ready.");
                    typeof(OnlineAcademyClient).GetMethod("SetStatus", Private).Invoke(online, new object[] { "Spojenie je pripravené. Kód aj rozpracovaná adresa zostávajú dostupné." });
                    Layout();
                    Require(Field("Kód miestnosti od kamaráta") == code && Field("Adresa servera") == address,
                        "An asynchronous status notification does not destroy input objects, focus or caret.");
                    Require(code.text == "AB3D45" && address.text.EndsWith(":4199"), "An asynchronous status never discards either draft.");
                    typeof(OnlineAcademyClient).GetField("commandsInFlight", Private).SetValue(online, 1);
                    typeof(OnlineAcademyClient).GetMethod("SetStatus", Private).Invoke(online, new object[] { "Čakáme na potvrdenie." });
                    Require(!join.interactable, "In-flight commands disable duplicate joins without rebuilding the form.");
                    typeof(OnlineAcademyClient).GetField("commandsInFlight", Private).SetValue(online, 0);
                    typeof(OnlineAcademyClient).GetMethod("SetStatus", Private).Invoke(online, new object[] { "Spojenie pripravené." });
                    Require(join.interactable && Field("Kód miestnosti od kamaráta") == code, "Completing a command restores the same action and input.");
                    code.text = "ABC"; Require(!join.interactable, "An incomplete room code cannot submit."); code.text = "AB3D45";
                    hud.ShowMultiplayer(); Layout();
                    Require(Field("Kód miestnosti od kamaráta").text == "AB3D45" && Field("Adresa servera").text.EndsWith(":4199"), "Explicit reopening also preserves both drafts.");
                    string localBeforeRecovery = SaveNormalization.ToJson(save);
                    typeof(OnlineAcademyClient).GetProperty("IdentityNeedsRecovery").SetValue(online, true);
                    typeof(OnlineAcademyClient).GetMethod("SetStatus", Private).Invoke(online, new object[] { "Uložené pripojenie neplatí." }); Layout();
                    var recover = Buttons().Single(b => Caption(b) == "Obnoviť pripojenie");
                    Require(recover.interactable && !Buttons().Single(b => Caption(b) == "Pripojiť sa kódom").interactable,
                        "An invalid stored identity exposes explicit recovery and blocks repeating the rejected join.");
                    Require(Field("Kód miestnosti od kamaráta").text == "AB3D45" && SaveNormalization.ToJson(save) == localBeforeRecovery,
                        "Showing recovery preserves the local profile and room draft.");
                    typeof(OnlineAcademyClient).GetProperty("IdentityNeedsRecovery").SetValue(online, false);
                    typeof(OnlineAcademyClient).GetMethod("SetStatus", Private).Invoke(online, new object[] { "Spojenie obnovené." }); Layout();
                    Require(!Buttons().Any(b => Caption(b) == "Obnoviť pripojenie") && Buttons().Single(b => Caption(b) == "Pripojiť sa kódom").interactable,
                        "A recovered identity restores the existing drafted join without extra setup.");
                    typeof(OnlineAcademyClient).GetProperty("Room").SetValue(online, new OnlineRoom { code = "ROOM19", players = new[] {
                        new OnlinePeer { id = "self", name = "PC test", pet = "zlomko", grade = 7 },
                        new OnlinePeer { id = "peer", name = "Web test", pet = "ember", grade = 7 } } });
                    hud.ShowMultiplayer(); Layout();
                    var challenges = Buttons().Where(b => Caption(b) == "Vyzvať na pet duel").ToArray();
                    Require(challenges.Length == 1, "A real room renders one available peer challenge and never a self challenge.");
                    online.Room.players = new[] { new OnlinePeer { id = "self", name = "PC test", pet = "zlomko", grade = 7 },
                        new OnlinePeer { id = "peer", name = "Web test", pet = "ember", grade = 7, battleId = "busy" } };
                    typeof(OnlineAcademyClient).GetMethod("SetStatus", Private).Invoke(online, new object[] { "Hráči v miestnosti." });
                    Require(!challenges.Last().interactable, "Challenge availability reads the current peer state rather than an old roster object.");
                    Require(Buttons().Any(b => Caption(b) == "Pulzná aréna s priateľmi"), "The real shared room links to the arena.");
                    var arena = new OnlineArenaMatch { id = "arena-fixture", status = "lobby", hostId = "self", layoutVersion = 2,
                        players = new[] { new OnlineArenaPlayer { id = "self", name = "PC test", ready = true },
                            new OnlineArenaPlayer { id = "peer", name = "Web test" } } };
                    online.Room.arena = arena;
                    Clear(); hud.ShowPulseArenaOnline(); Layout();
                    Require(!Buttons().Single(b => Caption(b) == "Spustiť zápas").interactable &&
                        Buttons().Any(b => Caption(b) == "Zrušiť pripravenosť"), "The host waits until both players are ready.");
                    arena.players[1].ready = true;
                    Clear(); hud.ShowPulseArenaOnline(); Layout();
                    Require(Buttons().Single(b => Caption(b) == "Spustiť zápas").interactable,
                        "The host can start once two players are ready.");
                    arena.status = "finished"; arena.players[1].score = 10; arena.players[0].score = 7;
                    Clear(); hud.ShowOnlinePulseArenaResults(arena); Layout();
                    var results = Body().GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
                    int first = Array.IndexOf(results, "1. Web test · 10 b.");
                    int second = Array.IndexOf(results, "2. PC test · ty · 7 b.");
                    Require(first >= 0 && second > first, "Arena results order the real server scores and mark the local player.");
                    arena.status = "lobby"; arena.mode = 1; arena.map = 1;
                    Clear(); hud.ShowPulseArenaOnline(); Layout();
                    Require(!Buttons().Single(b => Caption(b) == "Spustiť zápas").interactable,
                        "Two ready players can start FFA but do not fill a team lobby.");
                    arena.players[1].team = 1;
                    arena.players = arena.players.Concat(new[] {
                        new OnlineArenaPlayer { id = "blue", name = "Modrý hráč", team = 0, ready = true },
                        new OnlineArenaPlayer { id = "amber", name = "Jantárový hráč", team = 1, ready = true }
                    }).ToArray();
                    Clear(); hud.ShowPulseArenaOnline(); Layout();
                    Require(Buttons().Single(b => Caption(b) == "Spustiť zápas").interactable &&
                        Body().GetComponentsInChildren<Text>().Any(t => t.text == "Prílivová stanica · Tímový 2 na 2"),
                        "Exactly four ready players can launch the chosen team map.");
                    arena.status = "finished"; arena.winnerTeam = 0; arena.teamScoreA = 3; arena.teamScoreB = 1;
                    Clear(); hud.ShowOnlinePulseArenaResults(arena); Layout();
                    results = Body().GetComponentsInChildren<Text>().Select(t => t.text).ToArray();
                    Require(results.Contains("Modrý tím · vyhrané kolá 3") && results.Contains("Jantárový tím · vyhrané kolá 1"),
                        "Team results show the two actual round totals rather than sorting by individual eliminations.");
                    Require(save.Profile.Progress.XP == 0 && save.Profile.Progress.Coins == 0, "Inspecting the room interface neither sends requests nor grants rewards.");
                    RectTransform Body() => (RectTransform)type.GetProperty("Body").GetValue(fixture);
                    Button[] Buttons() => Body().GetComponentsInChildren<Button>();
                    InputField Field(string label) => Body().GetComponentsInChildren<InputField>().Single(f => f.name == "Input · " + label);
                    void Clear() => type.GetMethod("Clear").Invoke(fixture, null);
                    void Layout()
                    {
                        type.GetMethod("Layout").Invoke(fixture, null); pages++;
                        var body = Body(); var scroll = body.GetComponentInParent<ScrollRect>();
                        Require(scroll && scroll.viewport.rect.height * scale >= 44, "The actual room page retains a usable scroll viewport.");
                        foreach (var button in Buttons())
                        {
                            var rect = (RectTransform)button.transform; var text = button.GetComponentInChildren<Text>();
                            Require(rect.rect.height * scale >= 43.5f && rect.rect.width * scale >= 43.5f && text.preferredHeight <= text.rectTransform.rect.height + 1,
                                "Room actions retain full captions and44CSS targets: " + text.text);
                        }
                    }
                }
                Debug.Log("NUMERION_ONLINE_INTERFACE_PASSED: " + checks + " checks / " + pages + " actual room and arena layouts; uppercase join draft, server draft, input object retention across status events, command readiness, complete-code gating, live challenge availability, arena readiness and standings, and44CSS targets at4viewports×3scales. No requests, profile writes, GPU or physical-device claim.");
            }
            finally { ((IDisposable)fixture).Dispose(); }
        }
        private static string Caption(Button button) => button.GetComponentInChildren<Text>().text;
        private static void Require(bool value, string message) { checks++; if (!value) throw new InvalidOperationException("Online interface: " + message); }
    }
}
#endif
