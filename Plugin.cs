// TravelQuick 1.1.2 (SharpPluginLoader 2.0.0, MHW:IB 15.23 = build 421810).
//
// Shortens the travel scenes of your own hunter: the hub quest departure, fast travel, the wingdrake landing, the
// walk-in after arriving, the way back to camp after a faint and the way into and out of the tent.
//
// WHAT IT CHANGES (nothing else):
//   1. The playback speed of ONE animation layer, the master player's body layer [player+0x468]. It asks
//      SharpPluginLoader to hold that layer's speed (AnimationLayer.LockSpeed; SharpPluginLoader then writes the value
//      to layer+0x11C on every animation update) only while BOTH of these are true:
//        a) the master player's current action is one of these (action set 1; checked every frame by id, by the
//           action's table name and by its class name, so the hub list (Village) and the field list (Common) are
//           never mixed up - Common 75/78 are other actions):
//             depart (DepartSpeed): Village 75 FIELD_GO_YOKURYU (hub departure), Common 307 FAST_TRAVEL_GO,
//                                   Common 310 FIELD_GO_YOKURYU, Common 316 FAST_TRAVEL_GO_TO_EM   (cActFastTravelGo)
//             land   (LandSpeed):   Common 309 FAST_TRAVEL_LAND, 314 AREA_START_LAND, 317 FAST_TRAVEL_LAND_TO_EM,
//                                   319 AREA_START_LAND_NEAR_EM
//             walk   (WalkSpeed):   Common 313 / Village 78 FIELD_ARRIVE_WALK                     (cActFieldArriveWalk)
//             faint  (FaintSpeed):  Common 334 RESPAWN_CAT_KART                                   (cActRespawnCatKart)
//             tent   (TentSpeed):   Common 617 TENT_OUT                                           (cActTentOut)
//        b) and its current motion is one whose END moves the scene on:
//             depart: 0x60B0 only. Its end starts the departure delay timer (GoDelay). The lift-off 0x60B1 and the
//                     flight 0x60B2 stay at x1 (the departure ends with the fade).
//                     DepartCameraGuard: an event of this motion at frame ~105.5 moves the departure's camera step
//                     (act+0x38) from 0 to 2 and switches the camera to the lift-off view. At a high speed one update
//                     steps over several frames, so the speed is x1 from shortly before that frame (1.5 updates ahead at
//                     the wanted speed) until act+0x38 is no longer 0; then the rest of the motion is sped up again.
//             land:   0x60B4 (drop) and 0x60B5 (settle; the landing ends at its end). The hang 0x60B3 stays at x1: those
//                     states wait for the fade, the camera, the black hold timer and the wingdrake, which a faster
//                     animation does not shorten.
//                     0x60B5 slide guard: while 0x60B5 plays, the hunter slides onto the landing point over the slide
//                     time that the game writes just before it plays 0x60B5 (act+0x78 = 0.5 s of game time; act+0x70 in
//                     cActFastTravelLandToXLargeEm). An input that cancels the landing (a held stick, for example) ends
//                     it into RUN from about motion frame 50, whatever the speed, so a faster start would cut the slide
//                     short. The motion therefore stays at x1 until the slide time + 0.02 s of game time has passed
//                     since 0x60B5 started (about frame 31), and only the rest is sped up with LandSpeed. x1 for the
//                     whole motion when a value cannot be read or the slide time is not the game's 0.5 s (0.45-0.55
//                     accepted). The hold of the drop 0x60B4 is taken off when 0x60B5 starts (a hold is only for the
//                     motion it was taken for); 0x60B5 starts at x1 anyway.
//                     Next to a monster (act+0x90 = 1) the game plays 0x60B9 for the drop and 0x1A for the settle, with a
//                     slide of 1.2 s (new in 1.1.2): the same rule for 0x1A, x1 for 1.22 s (about frame 73 of 238). The end
//                     of 0x60B9 waits for the wingdrake, so it stays at x1.
//             walk:   0x301C. The stage-202 variant walk (act+0x40 = 1) has its own fade-in timer (act+0x44): it stays
//                     at x1 until that timer has run out (act+0x44 < 0, the game then starts the fade-in) and is sped
//                     up after that. If the motion ended before the timer ran out, that fade-in would never happen.
//             faint:  0x10A1 only (thrown off the cart, lying, getting up; 414 frames), and only in the action's last
//                     state (act+0x30 = 2), which waits for nothing but the end of this motion. The ride before it
//                     (0x10A0) stays at x1: there the hunter is carried by the cart, a unit of its own that is not sped
//                     up, and the ride ends when the cart says that it has arrived.
//             tent:   0x301C from frame 110, the same motion part as in the arrival walk. The action waits for nothing but
//                     its end; the tent is already unloaded and the hunter already placed when it starts.
//      Speed per group: 1 (off) to 10, default 10 (faint 5, tent 5). The action must be running (controller state 2).
//   2. The hold is removed (AnimationLayer.UnlockSpeed) when the motion or the action changes, when another action is
//      requested (OnPlayerAction, before the game starts it), after MaxSeconds (the longer faint motion: 2.5 times
//      that; or 1000 frames) of raised speed within one action (and no more than 8 holds per action), when the master player or its layer changes, after an error,
//      and on unload. Then, only if that layer is still the master player's live layer, its speed (layer+0x11C) is set
//      back to the speed seen before the hold (when it was 0.9-1.1) or to 1 (SharpPluginLoader's UnlockSpeed leaves the
//      last speed in place, so it has to be set back). A speed hold that another plugin set is never replaced or
//      removed: when the layer already holds a speed, or ours was replaced or removed, TravelQuick leaves the layer
//      alone until that travel action ends.
//   3. The timers: seven float fields (ShortTimers) of the game's player parameter object rPlayerParam (its pointer is at
//      exe+0x5011F58; another mod's pl_param may have set the values, those values are taken as the game's):
//        +0x1B30 GoDelay        after 0x60B0 ends, before the fade-out of a departure. It must stay above 0: at 0 the
//                               departure never starts its fade and never ends.
//        +0x1B34 GoFadeOut      fade-out of the field departures (fast travel), of the wall fast travel (Common 308)
//                               and of the Farcaster. Not of the hub departures (Village 75): their fade is started by
//                               other code and is not in rPlayerParam, so in the hub only GoDelay has an effect. That
//                               fade is deliberately not touched: the same fade is shared by other scene changes, such
//                               as the fade-in on arrival.
//        +0x1B38 LandBlackHold  black hold before the fast-travel landing; also the NPC landings.
//        +0x1B3C FadeIn         fade-in of the fast-travel landing (master player) and of the stage-202 variant walk.
//                               Not the quest-start landing (Common 314): its fade-in comes from the quest code.
//        +0x2044 / +0x2048 / +0x204C  FarGoFadeOut / FarGoHold / FarGoFadeIn: fade-out, hold and fade-in of the far
//                               variant of the fast-travel departure.
//      Two more fields have settings of their own (not ShortTimers; they are divided by the speed, never below 0.2 / 0.1):
//        +0x1434 (FaintSpeed)   fade-out after a faint (2.0 s here). The game reads it only for the master player, and the
//                               faint action goes on when the fade reports black, however long it takes. The game's own
//                               wait of 1.0 s BEFORE the fade (+0x1430) is NOT shortened: in that second the faint is
//                               counted (at the start of the action; by the quest host in multiplayer), and the action
//                               starts neither the fade nor the way back when that count ends the quest. The black hold
//                               and the fade-in at the camp (+0x143C / +0x1438) are not changed either; they cover the
//                               loading of the cart.
//        +0x3F24 (TentSpeed)    wait between walking into the tent and the game's own 0.5 s fade-out (0.9 s here). When it
//                               runs out the game tells the tent once that it was entered; nothing else reads the field.
//      Nothing of them is saved or sent online. The game reads some of them when a travel action starts and the others
//      later in the action (when the departure delay or the black hold runs out), so a change of Enabled or a write-back
//      by the watchdog during a travel reaches only the steps of that action that have not started yet. That is
//      harmless (cosmetic at most) only because every value written is the game's own value or a shorter one of at
//      least 0.02 (0x1B30 never 0; the fade code takes a duration of 0 or less as an instant cut). Keep both rules if
//      these writes are ever changed. The writes are not held back while a travel action runs: other hunters'
//      departures and landings, the NPC landings, Common 308 and the Farcaster read the same fields, so a hold-back for
//      the master player's actions would be partial, and it would delay the write-back when the mod is switched off.
//      Rules for every write:
//        - only with WriteProcessMemory on the own process, never inside the exe image, only to a committed
//          PAGE_READWRITE page that is not part of an image;
//        - only to the object that [exe+0x5011F58] points to at that moment, after checking that its class (the DTI
//          that its vtable slot 4 returns) is exactly rPlayerParam (DTI exe+0x500B3F8, name "rPlayerParam");
//        - only when the game's value looks like a time (GO delay: 0 < v < 10; the others: 0 <= v < 10);
//        - only a value of at least 0.02 (the two above: 0.2 / 0.1) that is SHORTER than the game's value (a setting at or above the game's value
//          leaves that field alone).
//      The game's values are remembered when written and written back when Enabled or ShortTimers is false (the two
//      above: when Enabled is false or their speed is 1; a changed speed starts from the game's value again), on unload,
//      and after 5 s without OnUpdate (SharpPluginLoader stopped calling the plugin's events), but only where the field
//      still holds TravelQuick's value; they are written again when OnUpdate runs with both on. If a field changes
//      under TravelQuick's value (the resource was reloaded in place, or another mod wrote it), the new value is taken
//      as the game's value and the shorter one is written again (at most 10 times per field and object, then left
//      alone). When [exe+0x5011F58] points to another object (resource reload), the old object is NOT written any more
//      (it may already be freed); its values are remembered in case it comes back, and the new object gets the short
//      values after 60 frames (a new object is first left alone, so a resource that is still being filled is not
//      written).
//   4. Its own files: TravelQuick.json (config) and, only when WriteLog is true, nativePC\plugins\CSharp\TravelQuick\logs\
//      (one START / END line per travel action with its length, its motions, its states, the departure camera step,
//      the timer values and the time the speed was raised; STATS per action; one TIMERS line per write). A few
//      problem lines (errors, an unreadable config) also go to the SharpPluginLoader log, at most 10 per session.
//
//   5. The tent's four fades (TentSpeed; new in 1.1.1). The game starts them with fixed numbers: 0.5 s out and 1 s in on the
//      way in, 2 s out and 2 s in on the way out, and the tent waits for all but the last of them to end. The fade is the first work of
//      sFade ([exe+0x500DED0], class checked; work at +0x38): mode +0x1C (1 out, 3 in), time left +0x2C, length in +0x30 /
//      out +0x34. The picture's darkness is worked out from length and time left, and a fade ends when no time is left. On
//      the first frame of such a fade both numbers are divided by TentSpeed (length at least 0.1 s), so it runs on from the
//      same darkness, only faster. Only while the master player's action is Common 615 TENT_IN, 616 TENT or 617
//      TENT_OUT, and only when the length is exactly the tent's own; each fade is changed once. The game sets both
//      numbers anew for every fade, so nothing has to be written back.
//
// WHAT IT NEVER TOUCHES:
//   - No other game memory is written: no other rPlayerParam field (in particular not the wingdrake thresholds, the
//     camera release or the walk start frame), not the action timers, states or fields, no other fade than the tent's own four, not the camera,
//     the wingdrake, quest / GUI / network / save data. Waits on loading, the wingdrake flight (the landing still waits
//     for the wingdrake's progress) or the network (an SOS join) stay exactly as long as before. The quest-start
//     landing (Common 314) gets nothing from ShortTimers; only its drop and settle motions are faster.
//   - A faint: the count of faints, the reward, the insurance skills, the messages to the other players and the quest
//     failure are all decided by the quest code when the faint starts. None of it reads the motions or the two fields
//     above, so none of it is skipped or changed, and the game's own steps at the end of the way back run at the end of
//     the faster one too. Multiplayer: if the host's word that the quest
//     is over comes later than about 1.4 s (without the mod 3 s) after the faint, the hunter is already on the way back
//     when it fails. The game handles that as it does when another hunter's faint ends the quest during the ride.
//   - The wingdrake thresholds must stay untouched: lowering them can make the hunter drop from higher up, and it would
//     also change other hunters' landings as this PC shows them. If ever, only as a separate opt-in setting, off by
//     default and tested in game first.
//   - No game function is called and no hook of its own is made. No packet is read, sent or changed. The ref
//     ActionInfo of OnPlayerAction is only read, never assigned. The only SharpPluginLoader calls are
//     AnimationLayer.LockSpeed / UnlockSpeed / LockedSpeed, the Speed write-back in 2., the config manager and its log.
//   - The speed: only the master player's layer; other hunters, the Palico, the wingdrake and monsters are never changed.
//     The timers in 3. are one global object, so they also shorten (all cosmetic, on this PC only): other hunters'
//     departures, landings and way into a tent as this PC shows them, NPC landings (black hold), the Farcaster fade-out and the wall
//     fast travel (Common 308) delay and fade-out.
// Reads use ReadProcessMemory only (a bad address fails instead of crashing the game). Nothing at all is read or
// changed unless the exe is build 421810 (PE timestamp 0x66D13CB6).
// Known cosmetic side effects: the wingdrake is not sped up, so the hunter starts the lift-off long before the
// wingdrake has come close (the short fade then hides it); in the arrival walk at x10 fewer updates fall inside the range
// that pulls the hunter onto the arrival spot, so the walk can end up to about 1.3 m short of it.
// After a fast get-up the cart may still be driving away, and after a fast tent exit the game's fade-in is still running
// (it also is without the plugin when a held stick ends the walk early).
// Known timing side effect (not cosmetic): with x10 on 0x60B0 and the short GoDelay, the timer that triggers the hub
// departure (the stage change or the queued departure command) runs out earlier than without the plugin (about 2 s on
// the author's setup, whose player parameters were already changed by another mod). The quest code's own fade and the
// departure messages that follow it move earlier by the same amount; only the ready status sent before the departure
// motion starts is unaffected.
// SharpPluginLoader internals touched besides LockSpeed: the plugin's own entry is removed from SharpPluginLoader's
// private config cache (ConfigManager.Configs) by reflection after loading, so SPL's save on unload cannot cut
// TravelQuick.json down to Name and Version.
// Enabled may also be switched while the game runs by another plugin that writes _config.Enabled by reflection (keep
// the names _config and Enabled). The next OnUpdate then takes the speed hold off and writes the timers back, or writes
// the short values again; for a switch during a travel see 3. If SharpPluginLoader stops calling the plugin's events
// during a hold (under 1 s), the speed stays until the plugin gets events again; the timers are written back after 5 s
// without events.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using SharpPluginLoader.Core;
using SharpPluginLoader.Core.Actions;
using SharpPluginLoader.Core.Components;
using SharpPluginLoader.Core.Configuration;
using SharpPluginLoader.Core.Entities;

namespace TravelQuick
{
    public class Config : IConfig
    {
        public string Name { get; set; } = "TravelQuick";
        // Config-format number. A file still at "1" (from a pre-release build) is moved to the current defaults once
        // (a speed still at the old default 3 becomes 10).
        public string Version { get; set; } = "2";
        // false = changes nothing (no speed, no timers; timers already written are written back); the log is still
        // written when WriteLog is true. Other plugins may switch this by reflection while the game runs; keep the name.
        public bool Enabled { get; set; } = true;
        // Animation speed while the departure's first motion 0x60B0 plays (hub departure, fast travel). 1 = off, at most 10.
        public float DepartSpeed { get; set; } = 10f;
        // Animation speed while the landing's drop 0x60B4 and settle 0x60B5 play. 1 = off, at most 10.
        public float LandSpeed { get; set; } = 10f;
        // Animation speed while the arrival walk 0x301C plays. 1 = off, at most 10.
        public float WalkSpeed { get; set; } = 10f;
        // After a faint: animation speed of the get-up at the camp (0x10A1), and the fade-out before it is shorter by the same
        // factor. 1 = off, at most 10. Read every frame (the menu may change it).
        public float FaintSpeed { get; set; } = 5f;
        // The tent: animation speed while walking out (0x301C); the wait before the fade-out on the way in and the tent's
        // four fades are shorter by the same factor. 1 = off, at most 10. Read every frame (the menu may change it).
        public float TentSpeed { get; set; } = 5f;
        // x1 around the lift-off camera event of 0x60B0 (frame ~105.5) until the departure's camera step has moved. false = no guard.
        public bool DepartCameraGuard { get; set; } = true;
        // Safety: at most this many seconds of raised speed within one travel action, then x1 until the action ends.
        public float MaxSeconds { get; set; } = 3f;
        // Shorter travel timers in rPlayerParam (seconds; at least 0.02 is written; a value at or above the game's value
        // leaves that field alone). false = the game's values (written back if they were changed).
        public bool ShortTimers { get; set; } = true;
        public float GoDelay { get; set; } = 0.05f;        // +0x1B30, delay after the first departure motion (never 0)
        public float GoFadeOut { get; set; } = 0.15f;      // +0x1B34, fade-out of fast travel / wall fast travel / the Farcaster (not the hub departures)
        public float LandBlackHold { get; set; } = 0.05f;  // +0x1B38, black hold before the fast-travel landing
        public float FadeIn { get; set; } = 0.3f;          // +0x1B3C, fade-in of the fast-travel landing / the stage-202 variant walk (act+0x40)
        public float FarGoFadeOut { get; set; } = 0.15f;   // +0x2044, far departure fade-out
        public float FarGoHold { get; set; } = 0.05f;      // +0x2048, far departure hold
        public float FarGoFadeIn { get; set; } = 0.3f;     // +0x204C, far departure fade-in
        // Write the own log file (nativePC\plugins\CSharp\TravelQuick\logs\). false (the default) = no log file or folder.
        public bool WriteLog { get; set; } = false;
    }

    public unsafe class Plugin : IPlugin
    {
        public string Name => "TravelQuick";
        public string Author => "LoneWolfYamamoto";
        private const string Ver = "1.1.2";
        private const string ConfigVersion = "2";
        private const uint Build421810 = 0x66D13CB6;
        private const long RvaPlayerMgr = 0x500ECA0;
        private const long RvaParam = 0x5011F58;      // rPlayerParam* (global)
        private const long RvaParamDti = 0x500B3F8;   // DTI of rPlayerParam
        private const float MinSpeed = 1f, MaxSpeed = 10f, DefaultSpeed = 10f, OldDefaultSpeed = 3f;
        private const int MaxLockedFrames = 1000;   // second safety: frames of raised speed within one action
        private const int MaxHoldsPerAction = 8;    // third safety: holds (lock after unlock) within one action
        private const float CamEventFrame = 105f;   // 0x60B0 frame of the lift-off camera event (seen at 105.4-105.9)
        private const float SlideMargin = 0.02f;    // 0x60B5 stays x1 this long after the slide time (game time; 0.5 + 0.02 = 0.52 s)
        private const float SlideUsual = 0.5f, SlideNear = 1.2f, SlideOff = 0.05f;   // the game's slide times (0x60B5, 0x1A) and how far off is accepted
        private const uint Settle = 0x60B5, SettleNear = 0x1A;     // the last motion of a landing: usually, and next to a monster
        private const float DefaultFaintSpeed = 5f, DefaultTentSpeed = 5f;
        private const float FaintTimeFactor = 2.5f; // 0x10A1 is 6.9 s long at x1: MaxSeconds times this (7.5 s) for the faint group
        private const float TimerFloor = 0.02f;     // never write a timer below this (0x1B30 = 0 would hang the departure)
        private const int MaxTimerChanges = 10;     // times a field may change under our value before it is left alone
        private const long WatchdogMs = 5000;       // write the timers back after this long without OnUpdate

        private enum Group { Depart = 0, Land = 1, Walk = 2, Faint = 3, Tent = 4 }
        private static readonly string[] GroupName = { "depart", "land", "walk", "faint", "tent" };
        private static readonly string[] GroupSetting = { "DepartSpeed", "LandSpeed", "WalkSpeed", "FaintSpeed", "TentSpeed" };

        private sealed class TravelAction
        {
            public int Set, Id;
            public string ActName, Class;
            public Group G;
            public bool HasState;   // the class has its state int at act+0x30 (only logged)
            public int SlideTime;   // land: offset of the 0x60B5 slide time (lerp duration) in the action object; 0 = none
        }

        // set 1 ids with their table name and class (the Common and the Village action lists)
        private static readonly TravelAction[] Table =
        {
            new TravelAction { Set = 1, Id = 75,  ActName = "Village::FIELD_GO_YOKURYU",       Class = "nHmAction::cActFastTravelGo",              G = Group.Depart, HasState = true },
            new TravelAction { Set = 1, Id = 307, ActName = "Common::FAST_TRAVEL_GO",          Class = "nHmAction::cActFastTravelGo",              G = Group.Depart, HasState = true },
            new TravelAction { Set = 1, Id = 310, ActName = "Common::FIELD_GO_YOKURYU",        Class = "nHmAction::cActFastTravelGo",              G = Group.Depart, HasState = true },
            new TravelAction { Set = 1, Id = 316, ActName = "Common::FAST_TRAVEL_GO_TO_EM",    Class = "nHmAction::cActFastTravelGo",              G = Group.Depart, HasState = true },
            // slide time: the landing writes 0.5 to act+0x78 (lerp at act+0x58) just before it plays 0x60B5;
            // cActFastTravelLandToXLargeEm writes 0.5 to act+0x70 (lerp at act+0x50)
            new TravelAction { Set = 1, Id = 309, ActName = "Common::FAST_TRAVEL_LAND",        Class = "nHmAction::cActFastTravelLand",            G = Group.Land,   HasState = true,  SlideTime = 0x78 },
            new TravelAction { Set = 1, Id = 314, ActName = "Common::AREA_START_LAND",         Class = "nHmAction::cActAreaStartLand",             G = Group.Land,   HasState = true,  SlideTime = 0x78 },
            new TravelAction { Set = 1, Id = 317, ActName = "Common::FAST_TRAVEL_LAND_TO_EM",  Class = "nHmAction::cActFastTravelLandToXLargeEm",  G = Group.Land,   HasState = false, SlideTime = 0x70 },
            new TravelAction { Set = 1, Id = 319, ActName = "Common::AREA_START_LAND_NEAR_EM", Class = "nHmAction::cActAreaStartLandNearEm",       G = Group.Land,   HasState = true,  SlideTime = 0x78 },
            new TravelAction { Set = 1, Id = 313, ActName = "Common::FIELD_ARRIVE_WALK",       Class = "nHmAction::cActFieldArriveWalk",           G = Group.Walk,   HasState = false },
            new TravelAction { Set = 1, Id = 78,  ActName = "Village::FIELD_ARRIVE_WALK",      Class = "nHmAction::cActFieldArriveWalk",           G = Group.Walk,   HasState = false },
            new TravelAction { Set = 1, Id = 334, ActName = "Common::RESPAWN_CAT_KART",        Class = "nHmAction::cActRespawnCatKart",            G = Group.Faint,  HasState = true },
            new TravelAction { Set = 1, Id = 617, ActName = "Common::TENT_OUT",                Class = "nHmAction::cActTentOut",                   G = Group.Tent,   HasState = false },
        };

        // the only motions that are sped up, per group
        private static readonly uint[][] Motions =
        {
            new uint[] { 0x60B0 },           // depart: first motion (its end arms the departure delay timer)
            new uint[] { 0x60B4, Settle, SettleNear },   // land: drop, settle (the landing ends at the end of the settle)
            new uint[] { 0x301C },           // walk: the arrival walk (the action ends at its end)
            new uint[] { 0x10A1 },           // faint: off the cart and up (the action ends at its end); not the ride 0x10A0
            new uint[] { 0x301C },           // tent: walking out (the action ends at its end); not the quest variant 0x314D
        };

        private Config _config;
        private volatile bool _memOk;
        private long _exe, _exeEnd;
        private readonly float[] _speed = { 1f, 1f, 1f };
        private float _maxSeconds = 3f;

        // the speed of a group now: the three travel speeds are taken at load, the faint and tent speeds are read every time
        private float SpeedOf(Group g) => g switch
        {
            Group.Faint => LiveSpeed(_config.FaintSpeed, DefaultFaintSpeed),
            Group.Tent => LiveSpeed(_config.TentSpeed, DefaultTentSpeed),
            _ => _speed[(int)g]
        };
        private static float LiveSpeed(float v, float normal) => float.IsFinite(v) ? Math.Clamp(v, MinSpeed, MaxSpeed) : normal;

        // ---------- safe memory access (reads: ReadProcessMemory; the only writes: the timers and the tent's fades, WriteProcessMemory) ----------
        [DllImport("kernel32.dll", SetLastError = false)]
        private static extern bool ReadProcessMemory(IntPtr process, IntPtr address, void* buffer, nint size, out nint done);
        [DllImport("kernel32.dll", SetLastError = false)]
        private static extern bool WriteProcessMemory(IntPtr process, IntPtr address, void* buffer, nint size, out nint done);
        [DllImport("kernel32.dll", SetLastError = false)]
        private static extern nint VirtualQuery(IntPtr address, void* buffer, nint length);
        private static readonly IntPtr Self = new(-1);
        private static bool Plausible(long p) => p >= 0x10000 && p < 0x7FFF_FFFF_0000 && (p & 7) == 0;
        private static bool TryRead<T>(long address, out T value) where T : unmanaged
        {
            value = default;
            if (address < 0x10000 || address >= 0x7FFF_FFFF_0000) return false;
            T v;
            if (!ReadProcessMemory(Self, new IntPtr(address), &v, sizeof(T), out var n) || n != sizeof(T)) return false;
            value = v;
            return true;
        }
        private static long P(long a) => a != 0 && TryRead(a, out long v) && Plausible(v) ? v : 0;
        private static long Raw(long a) => a != 0 && TryRead(a, out long v) ? v : 0; // a pointer that need not be 8-aligned (text)
        private static int I(long a, int f = -99999) => a != 0 && TryRead(a, out int v) ? v : f;
        private static uint U(long a, uint f = 0xFFFFFFFF) => a != 0 && TryRead(a, out uint v) ? v : f;
        private static byte B(long a, byte f = 0xFF) => a != 0 && TryRead(a, out byte v) ? v : f;
        private static float F(long a, float f = float.NaN) => a != 0 && TryRead(a, out float v) ? v : f;
        private static bool Alive(long u) => u != 0 && (B(u + 0xC, 0) & 0xE) != 0;
        private static string Cstr(long a, int max = 64)
        {
            if (a < 0x10000) return null;
            var b = new byte[max];
            int n = 0;
            for (; n < max; n++)
            {
                if (!TryRead(a + n, out byte c)) return n > 0 ? Encoding.ASCII.GetString(b, 0, n) : null;
                if (c == 0) break;
                if (c < 0x20 || c > 0x7E) return null;
                b[n] = c;
            }
            return n == 0 ? null : Encoding.ASCII.GetString(b, 0, n);
        }

        // the DTI that vtable slot 4 returns ("48 8D 05 rel32 C3"), read only, never called; 0 when not of that form
        private long DtiOf(long vt)
        {
            if (vt < _exe || vt >= _exeEnd || !TryRead(vt + 0x20, out long fn) || fn < _exe || fn >= _exeEnd) return 0;
            var b = new byte[8];
            for (int i = 0; i < 8; i++) if (!TryRead(fn + i, out b[i])) return 0;
            if (b[0] != 0x48 || b[1] != 0x8D || b[2] != 0x05 || b[7] != 0xC3) return 0;
            return fn + 7 + BitConverter.ToInt32(b, 3);
        }

        // class name from that DTI
        private readonly Dictionary<long, string> _className = new();
        private string ClassName(long vt)
        {
            if (vt == 0) return "-";
            if (_className.TryGetValue(vt, out var s)) return s;
            long dti = DtiOf(vt);
            s = dti != 0 ? Cstr(Raw(dti + 8), 96) : null;
            s ??= vt >= _exe && vt < _exeEnd ? $"vt+0x{vt - _exe:X}" : $"vt 0x{vt:X}";
            if (_className.Count < 4096) _className[vt] = s;
            return s;
        }

        // the master player, found with reads only (sPlayer slots whose key equals [sPlayer+0xAE40])
        private long MasterPlayer()
        {
            long sp = P(_exe + RvaPlayerMgr);
            if (sp == 0 || !TryRead(sp + 0xAE40, out long key)) return 0;
            for (int i = 0; i < 24; i++)
            {
                long e = sp + 0x40 + i * 0x740L;
                if (I(e + 0x10, -1) < 0 && I(e + 0x14, -1) < 0) continue;
                if (!TryRead(e + 0x08, out long k) || k != key) continue;
                long p = P(e + 0x18);
                return Alive(p) ? p : 0;
            }
            return 0;
        }

        // the action object [[pl+0x6230+set*0x10]+id*8] of the main action controller (pl+0x61C8)
        private static long ActionObject(long pl, int set, int id)
        {
            if (set < 0 || set > 3 || id < 0) return 0;
            long list = P(pl + 0x6230 + set * 0x10L);
            if (list == 0 || (uint)id >= U(pl + 0x6238 + set * 0x10L, 0)) return 0;
            return P(list + id * 8L);
        }

        // ---------- own log ----------
        private readonly object _logLock = new();
        private StreamWriter _w;
        private string _logPath;
        private long _frame;
        private void OpenLog()
        {
            lock (_logLock)
            {
                if (_w != null) return;
                try
                {
                    var exe = Process.GetCurrentProcess().MainModule?.FileName;
                    var root = exe != null ? Path.GetDirectoryName(exe) : Environment.CurrentDirectory;
                    var dir = Path.Combine(root, "nativePC", "plugins", "CSharp", "TravelQuick", "logs");
                    Directory.CreateDirectory(dir);
                    _logPath = Path.Combine(dir, $"TravelQuick_{DateTime.Now:yyyy-MM-dd_HHmmss}.log");
                    var fs = new FileStream(_logPath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
                    _w = new StreamWriter(fs, new UTF8Encoding(false)) { AutoFlush = true };
                }
                catch { _w = null; _logPath = null; }
            }
        }
        private void Write(string s)
        {
            lock (_logLock)
            {
                try { _w?.WriteLine($"{DateTime.Now:HH:mm:ss.fff} F{Interlocked.Read(ref _frame)} {s}"); } catch { }
            }
        }

        // a problem (an error, an unreadable config): the own log as usual, and also the SharpPluginLoader log so that it
        // is seen with WriteLog off; at most 10 such lines per session in the SharpPluginLoader log
        private int _splProblems;
        private void Problem(string s)
        {
            Write(s);
            if (Interlocked.Increment(ref _splProblems) <= 10)
            {
                try { Log.Warn("[TravelQuick] " + s); } catch { }
            }
        }

        // ---------- load / unload ----------
        public PluginData Initialize()
        {
            try { return new PluginData(); }
            catch { return new PluginData(); }
        }

        public void OnImGuiFreeRender() => EmbeddedModMenu.EmbeddedMenu.Draw();

        public void OnLoad()
        {
            EmbeddedModMenu.EmbeddedMenu.Attach(this);
            try
            {
                var notes = new List<string>();
                var problems = new List<string>();   // also go to the SharpPluginLoader log (see Problem)
                bool readOk = true;
                try { _config = ConfigManager.GetConfig<Config>(this) ?? new Config(); }
                catch (Exception e) { readOk = false; _config = new Config(); problems.Add($"could not read TravelQuick.json, defaults used: {e.Message}"); }
                if (readOk)
                {
                    if (_config.Version != ConfigVersion) notes.Add(MoveConfig());
                    try { ConfigManager.SaveConfig<Config>(this); }   // writes the file with defaults on first run
                    catch (Exception e) { problems.Add($"could not write TravelQuick.json, the values read are used: {e.Message}"); }
                }
                // Take the config out of SharpPluginLoader's cache: when it unloads a plugin it re-saves the cached config
                // typed as IConfig, which would cut the file down to Name and Version. This plugin never saves it again.
                try
                {
                    var f = typeof(ConfigManager).GetField("Configs", BindingFlags.NonPublic | BindingFlags.Static);
                    if (f?.GetValue(null) is System.Collections.IDictionary d) { var k = Author + ":" + Name; if (d.Contains(k)) d.Remove(k); }
                    else problems.Add("SharpPluginLoader's config cache (ConfigManager.Configs) was not found (another SharpPluginLoader version?); " +
                                      "SharpPluginLoader may cut TravelQuick.json down to Name and Version when the game closes");
                }
                catch (Exception e) { problems.Add($"could not take TravelQuick.json out of SharpPluginLoader's config cache: {e.Message}"); }
                if (_config.WriteLog) OpenLog();
                foreach (var n in notes) Write(n);
                foreach (var n in problems) Problem(n);

                _speed[(int)Group.Depart] = ClampSpeed(_config.DepartSpeed, "DepartSpeed");
                _speed[(int)Group.Land] = ClampSpeed(_config.LandSpeed, "LandSpeed");
                _speed[(int)Group.Walk] = ClampSpeed(_config.WalkSpeed, "WalkSpeed");
                float ms = _config.MaxSeconds;
                if (float.IsNaN(ms) || float.IsInfinity(ms)) { Write($"MaxSeconds {ms} is not a number, 3 used"); ms = 3f; }
                _maxSeconds = Math.Clamp(ms, 0.5f, 20f);
                if (_maxSeconds != ms) Write($"MaxSeconds {ms:0.###} is outside 0.5-20, {_maxSeconds:0.###} used");
                float[] want = { _config.GoDelay, _config.GoFadeOut, _config.LandBlackHold, _config.FadeIn,
                                 _config.FarGoFadeOut, _config.FarGoHold, _config.FarGoFadeIn };
                for (int i = 0; i < want.Length; i++) _timers[i].Want = TimerSetting(want[i], _timers[i]);

                uint stamp = 0;
                try
                {
                    var m = Process.GetCurrentProcess().MainModule;
                    if (m != null) { _exe = m.BaseAddress.ToInt64(); _exeEnd = _exe + m.ModuleMemorySize; }
                }
                catch { _exe = 0; }
                if (_exe != 0 && TryRead(_exe + 0x3C, out int lfanew) && lfanew > 0 && lfanew < 0x1000 && TryRead(_exe + lfanew + 8, out uint ts)) stamp = ts;
                Interlocked.Exchange(ref _lastUpdateMs, _clock.ElapsedMilliseconds);
                _memOk = stamp == Build421810; // volatile write, last: everything it guards is ready
                if (_memOk) _watchdog = new System.Threading.Timer(Watchdog, null, 1000, 1000);
                var tm = new StringBuilder();
                foreach (var t in _timers) if (!t.PerSpeed) tm.Append($" {t.Off:X}={t.Want:0.###}");
                var msg = $"loaded {Ver}: enabled={_config.Enabled}, depart x{_speed[0]:0.##} (Village 75, Common 307/310/316, motion 0x60B0, " +
                          $"camera guard {(_config.DepartCameraGuard ? "on" : "off")}), " +
                          $"land x{_speed[1]:0.##} (Common 309/314/317/319, motions 0x60B4/0x60B5/0x1A), walk x{_speed[2]:0.##} (Common 313, Village 78, motion 0x301C), " +
                          $"faint x{SpeedOf(Group.Faint):0.##} (Common 334, motion 0x10A1; rPlayerParam 1434), tent x{SpeedOf(Group.Tent):0.##} (Common 617, motion 0x301C; rPlayerParam 3F24; its fades), " +
                          $"max {_maxSeconds:0.##} s / {MaxLockedFrames} frames raised per action, short timers {(_config.ShortTimers ? "on" : "off")} (rPlayerParam" +
                          $"{tm}, never below {TimerFloor}, never longer than the game's), exe=0x{_exe:X} timestamp=0x{stamp:X8} " +
                          $"({(_memOk ? "421810, on" : "NOT 421810, the plugin does nothing")}), log={(_logPath != null ? "logs\\" + Path.GetFileName(_logPath) : "(off)")}";
                Log.Info("[TravelQuick] " + msg);
                Write(msg);
            }
            catch (Exception e)
            {
                _memOk = false;
                try { Log.Warn($"[TravelQuick] load failed, the plugin does nothing: {e.Message}"); } catch { }
                Write($"load failed, the plugin does nothing: {e.GetType().Name}: {e.Message}");
            }
        }

        // a TravelQuick.json with Version "1" (pre-release build): a speed still at the old default 3 becomes the new
        // default 10 (once)
        private string MoveConfig()
        {
            string old = _config.Version ?? "-";
            var moved = new List<string>();
            if (_config.DepartSpeed == OldDefaultSpeed) { _config.DepartSpeed = DefaultSpeed; moved.Add("DepartSpeed 3 -> 10"); }
            if (_config.LandSpeed == OldDefaultSpeed) { _config.LandSpeed = DefaultSpeed; moved.Add("LandSpeed 3 -> 10"); }
            if (_config.WalkSpeed == OldDefaultSpeed) { _config.WalkSpeed = DefaultSpeed; moved.Add("WalkSpeed 3 -> 10"); }
            _config.Version = ConfigVersion;
            return $"TravelQuick.json was Version {old}; moved to Version {ConfigVersion}: " +
                   (moved.Count > 0 ? string.Join(", ", moved) : "no speed was at the old default 3, the speeds are kept") +
                   "; settings that were not in the file (DepartCameraGuard, ShortTimers and the timer values) take their defaults";
        }

        private float ClampSpeed(float v, string what)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) { Write($"{what} {v} is not a number, {DefaultSpeed} used"); return DefaultSpeed; }
            if (v < MinSpeed) { Write($"{what} {v:0.###} is below 1, 1 (off) used"); return 1f; }
            if (v > MaxSpeed) { Write($"{what} {v:0.###} is above {MaxSpeed}, {MaxSpeed} used"); return MaxSpeed; }
            return v;
        }

        private float TimerSetting(float v, TimerField t)
        {
            if (float.IsNaN(v) || float.IsInfinity(v)) { Write($"{t.Setting} {v} is not a number, {t.Default} used"); return t.Default; }
            if (v < TimerFloor) { Write($"{t.Setting} {v:0.###} is below {TimerFloor}, {TimerFloor} used (a timer is never written below it)"); return TimerFloor; }
            return v;
        }

        public void OnUnload()
        {
            EmbeddedModMenu.EmbeddedMenu.Detach();
            try
            {
                try { _watchdog?.Dispose(); } catch { }
                _watchdog = null;
                try
                {
                    double now = Now;
                    if (_memOk && _locked)
                    {
                        long pl = 0;
                        try { pl = MasterPlayer(); } catch { }
                        Unlock(pl != 0 ? P(pl + 0x468) : 0, now, "unload");
                    }
                    if (_cur != null) EndAction(now, "(unload)", "-");
                }
                catch { }
                try
                {
                    lock (_timerLock)
                    {
                        _unloaded = true;
                        if (_memOk && AnyWritten())
                        {
                            long r = P(_exe + RvaParam);
                            if (r != 0 && r == _rpp) Restore(r, "unload");
                            else Write($"TIMERS: not written back on unload: [exe+0x5011F58] is now 0x{r:X}, not 0x{_rpp:X}");
                        }
                    }
                }
                catch { }
                try
                {
                    WriteStats("unload");
                    Write("unload");
                }
                catch { }
                lock (_logLock) { try { _w?.Dispose(); } catch { } _w = null; }
            }
            catch { }
        }

        // ---------- OnPlayerAction: read only; takes our hold off when another action is requested ----------
        private readonly ConcurrentQueue<(int set, int id)> _requests = new();
        private readonly List<(int set, int id, long frame)> _pending = new();
        private volatile int _updateThread;
        private int _actionErrors;

        public void OnPlayerAction(Player player, ref ActionInfo action)
        {
            try
            {
                if (_config == null || !_memOk || player == null) return;
                int set = action.ActionSet, id = action.ActionId;   // read only, never assigned
                long inst = player.Instance;
                long pl = Interlocked.Read(ref _pl);
                if (pl == 0 || inst != pl) return;                  // only the master player that OnUpdate follows
                _requests.Enqueue((set, id));
                // Another action is requested while the speed is raised: take the hold off now, before the game starts
                // the next action's motion. Only on the thread that OnUpdate runs on.
                if (_locked && Environment.CurrentManagedThreadId == _updateThread && (set != _cs || id != _ci))
                    Unlock(P(pl + 0x468), Now, $"action {set}:{id} requested");
            }
            catch (Exception e)
            {
                if (++_actionErrors <= 20) Problem($"OnPlayerAction error: {e.GetType().Name}: {e.Message}");
            }
        }

        // ---------- per-frame state ----------
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private double Now => _clock.Elapsed.TotalSeconds;
        private int _updateErrors, _timerErrors;
        private long _pl;                        // master player of the last frame (compared only)

        // current action of the master player
        private int _cs = int.MinValue, _ci = int.MinValue;
        private long _act;
        private string _curName = "-";
        private TravelAction _cur;               // null when the current action is not a travel action
        private double _curSince;
        private long _curFrame0;
        private float _curActive;                // act+0x8, the action's own game time
        private int _curState, _curCam;
        private uint _mot;
        private double _motSince;
        private float _motFrame, _motMax, _motTopSpeed;
        private readonly List<string> _motions = new();
        private readonly List<string> _states = new();
        private double _raisedSec;
        private int _raisedFrames, _locks;
        private bool _capped, _handsOff;
        private string _lastNote;

        // the speed hold
        private bool _locked;
        private long _lockedLayer;
        private float _lockedSpeed = 1f, _savedSpeed = 1f;
        private uint _lockedMot = 0xFFFFFFFF;    // the motion the hold was taken for
        private double _lockAt;
        private int _lockFrames;
        private int _nLocks, _nActions;

        private readonly Dictionary<string, (int n, double sum, double min, double max, double raised)> _stats = new();

        private void ClearAction()
        {
            _cur = null;
            _curActive = 0f;
            _curState = int.MinValue;
            _curCam = int.MinValue;
            _mot = 0xFFFFFFFF;
            _motTopSpeed = 1f;
            _motions.Clear();
            _states.Clear();
            _raisedSec = 0;
            _raisedFrames = 0;
            _locks = 0;
            _capped = false;
            _handsOff = false;
            _lastNote = null;
        }

        public void OnUpdate(float deltaTime)
        {
            EmbeddedModMenu.EmbeddedMenu.Update();
            try
            {
                Interlocked.Increment(ref _frame);
                if (_config == null || !_memOk) return;
                Interlocked.Exchange(ref _lastUpdateMs, _clock.ElapsedMilliseconds);
                _updateThread = Environment.CurrentManagedThreadId;
                double now = Now;
                while (_requests.TryDequeue(out var rq)) if (_pending.Count < 32) _pending.Add((rq.set, rq.id, _frame));
                _pending.RemoveAll(r => _frame - r.frame > 10);

                try { TimersFrame(); }
                catch (Exception e) { if (++_timerErrors <= 20) Problem($"timer error: {e.GetType().Name}: {e.Message}"); }

                long pl = MasterPlayer();
                long layer = pl != 0 ? P(pl + 0x468) : 0;
                if (pl != _pl)
                {
                    if (_locked) Unlock(layer, now, "the master player changed or is gone");
                    if (_cur != null) EndAction(now, "(the master player changed or is gone)", "-");
                    ClearAction();
                    _cs = int.MinValue; _ci = int.MinValue; _act = 0; _curName = "-";
                    Interlocked.Exchange(ref _pl, pl);
                }
                if (pl == 0) return;
                if (_locked && layer != _lockedLayer) Unlock(layer, now, "the animation layer changed");

                int cs = I(pl + 0x6274), ci = I(pl + 0x6278);
                long act = ActionObject(pl, cs, ci);
                if (cs != _cs || ci != _ci || act != _act) ActionChanged(now, layer, cs, ci, act);
                try { TentFade(); }
                catch (Exception e) { if (++_fadeErrors <= 20) Problem($"tent fade error: {e.GetType().Name}: {e.Message}"); }
                if (_cur == null)
                {
                    if (_locked) Unlock(layer, now, "not a travel action");
                    return;
                }
                TravelFrame(now, deltaTime, pl, layer, act);
            }
            catch (Exception e)
            {
                if (++_updateErrors <= 20) Problem($"update error: {e.GetType().Name}: {e.Message}");
                // never leave a hold behind after an error
                try
                {
                    if (_locked)
                    {
                        long pl = MasterPlayer();
                        Unlock(pl != 0 ? P(pl + 0x468) : 0, Now, "error");
                    }
                }
                catch { }
            }
        }

        private static TravelAction Find(int set, int id, string name)
        {
            if (name == null) return null;
            foreach (var t in Table) if (t.Set == set && t.Id == id && t.ActName == name) return t;
            return null;
        }

        private void ActionChanged(double now, long layer, int cs, int ci, long act)
        {
            string name = act != 0 ? Cstr(Raw(act + 0x20)) : null;
            int idx = _pending.FindIndex(r => r.set == cs && r.id == ci);
            bool viaDoAction = idx >= 0;
            if (viaDoAction) _pending.RemoveAt(idx);
            string next = $"{cs}:{ci} {name ?? "-"}";
            string how = viaDoAction ? "DoAction" : "switch";
            if (_locked) Unlock(layer, now, $"next action {next}");
            if (_cur != null) EndAction(now, next, how);
            ClearAction();
            _cs = cs; _ci = ci; _act = act; _curName = name ?? "-";
            var t = Find(cs, ci, name);
            if (t == null) return;
            string cls = ClassName(P(act));
            if (cls != t.Class)
            {
                Write($"{next}: class {cls}, expected {t.Class}; not treated as a travel action");
                return;
            }
            _cur = t;
            _curSince = now;
            _curFrame0 = _frame;
            _nActions++;
            float sp = SpeedOf(t.G);
            Write($"START {next} ({cls}; {GroupName[(int)t.G]} x{sp:0.##}{(_config.Enabled ? "" : ", Enabled is false: speed not changed")}; {how}); " +
                  $"timers now:{TimerValues()}");
        }

        private void TravelFrame(double now, float dt, long pl, long layer, long act)
        {
            var t = _cur;
            float active = F(act + 0x8);
            if (!float.IsNaN(active)) _curActive = active;

            // motion
            uint mot = U(pl + 0x55B8);
            float fr = F(layer + 0x10C), mx = F(layer + 0x114);
            if (mot != _mot) MotionChanged(now, mot, fr, mx);
            else
            {
                if (!float.IsNaN(fr)) _motFrame = fr;
                if (mx > _motMax) _motMax = mx;
            }

            // state and the GO camera step (logged only; the camera step is also used by the depart guard)
            if (t.HasState)
            {
                int st = I(act + 0x30);
                if (st != _curState)
                {
                    _curState = st;
                    if (_states.Count < 24) _states.Add($"{st}@{now - _curSince:0.000}");
                    Write($"  state {st} at +{now - _curSince:0.000} s (game {_curActive:0.000} s, motion 0x{mot:X})");
                }
            }
            if (t.G == Group.Depart)
            {
                int cam = I(act + 0x38);
                if (cam != _curCam)
                {
                    _curCam = cam;
                    if (_states.Count < 24) _states.Add($"cam{cam}@{now - _curSince:0.000}");
                    Write($"  camera step {cam} at +{now - _curSince:0.000} s (game {_curActive:0.000} s, motion 0x{mot:X} frame {fr:0.#})");
                }
            }

            float want = Want(t, pl, act, mot, fr, dt, out string why, out bool note);
            if (want <= 1f && note && why != _lastNote)
            {
                _lastNote = why;
                Write($"  not sped up: {why}");
            }

            // is our hold still in place?
            if (_locked)
            {
                float? held = Held(_lockedLayer);
                if (held != _lockedSpeed)
                {
                    _locked = false;
                    _handsOff = true;
                    _raisedSec += now - _lockAt;
                    _raisedFrames += _lockFrames;
                    _lockedLayer = 0;
                    Write($"  the speed hold was {(held.HasValue ? $"replaced by another plugin (now x{held.Value:0.##})" : "removed by another plugin")}; " +
                          "TravelQuick leaves the layer alone until this action ends");
                }
            }

            if (_locked)
            {
                _lockFrames++;
                double raised = _raisedSec + (now - _lockAt);
                int raisedFrames = _raisedFrames + _lockFrames;
                if (want <= 1f) Unlock(layer, now, why);
                // a hold is only for the motion it was taken for: the drop 0x60B4's x10 must not run on into the settle
                // 0x60B5, which stays at x1 for the slide (a new hold is taken when a raised speed is wanted again)
                else if (mot != _lockedMot) Unlock(layer, now, $"motion 0x{mot:X} started; a new hold is taken for it");
                else if (raised > (t.G == Group.Faint ? _maxSeconds * FaintTimeFactor : _maxSeconds) || raisedFrames > MaxLockedFrames)
                {
                    _capped = true;
                    Unlock(layer, now, $"safety limit: {raised:0.000} s / {raisedFrames} frames raised in this action");
                }
            }
            else if (want > 1f && !_capped && !_handsOff && layer != 0)
            {
                float? held = Held(layer);
                if (_locks >= MaxHoldsPerAction)
                {
                    _capped = true;
                    Write($"  safety limit: {_locks} holds in this action already; no more until it ends");
                }
                else if (held.HasValue)
                {
                    _handsOff = true;
                    Write($"  another plugin already holds the speed of this layer (x{held.Value:0.##}); this action is not sped up");
                }
                else Lock(layer, now, want, mot);
            }
            if (_locked && _lockedSpeed > _motTopSpeed) _motTopSpeed = _lockedSpeed;
        }

        // the speed wanted this frame; note = the reason is worth one log line
        private float Want(TravelAction t, long pl, long act, uint mot, float fr, float dt, out string why, out bool note)
        {
            note = false;
            if (!_config.Enabled) { why = "Enabled is false"; note = true; return 1f; }
            float speed = SpeedOf(t.G);
            if (speed <= 1f) { why = $"{GroupSetting[(int)t.G]} is 1"; note = true; return 1f; }
            if (I(pl + 0x6270) != 2) { why = "the action is not running yet"; return 1f; }
            if (Array.IndexOf(Motions[(int)t.G], mot) < 0) { why = $"motion 0x{mot:X} is not sped up"; return 1f; }
            if (t.G == Group.Depart && _config.DepartCameraGuard && mot == 0x60B0 && I(act + 0x38, -1) == 0)
            {
                // the lift-off camera event of 0x60B0 (frame ~105.5) has not moved the GO's camera step yet: x1 from 1.5
                // updates (at the wanted speed) before that frame, so the update that reaches it runs at x1
                float step = (dt > 0f && dt < 0.25f ? dt : 1f / 60f) * 60f * speed;
                if (float.IsNaN(fr) || fr + 1.5f * step + 0.5f >= CamEventFrame)
                {
                    why = "the lift-off camera event (0x60B0 frame ~105.5) has not moved the camera step yet (DepartCameraGuard)";
                    note = true;
                    return 1f;
                }
            }
            // the ride (states 0 and 1) belongs to the cart; only state 2 waits for nothing but the end of the motion
            if (t.G == Group.Faint && I(act + 0x30) != 2) { why = "still on the cart"; return 1f; }
            if (t.G == Group.Walk)
            {
                byte variant = B(act + 0x40, 1);
                float timer = F(act + 0x44, 1f);
                // x1 only until the game's own trigger "timer < 0" has started the fade-in (the game counts the timer down
                // and calls FadeIn([0x1B3C]) in the same update in which it drops below 0, before this is read). A failed
                // read gives 1 / 1f, so x1; a NaN timer also keeps x1.
                if (variant != 0 && !(timer < 0f))
                {
                    // fixed text (no timer value), so it is logged once and not on every frame of the countdown
                    why = "the stage-202 variant walk (act+0x40 = 1) has its own 0.6 s fade-in timer: x1 until it runs out";
                    note = true;
                    return 1f;
                }
            }
            if (t.G == Group.Land && (mot == Settle || mot == SettleNear))
            {
                // The settle motion slides the hunter onto the landing point over the slide time of GAME time (state 5),
                // which the game writes just before it plays 0x60B5. The landing ends at the end of the motion, and an
                // input that cancels the landing (the stick held) ends it into RUN from about motion frame 50, whatever the
                // time; nothing in state 5 waits for the slide. So x1 until the slide time + SlideMargin of game time has
                // passed since 0x60B5 started (about frame 31), then the full speed for the rest (a hold taken only then
                // cannot cut the slide, by the motion end or by a cancel at frame ~50).
                float active = F(act + 0x8, float.NaN);
                float slide = t.SlideTime != 0 ? F(act + t.SlideTime, float.NaN) : float.NaN;
                float usual = mot == SettleNear ? SlideNear : SlideUsual;   // next to a monster the slide ends at about frame 73
                if (float.IsNaN(_b5Start) || float.IsNaN(active))
                {
                    why = "the landing slide: a value could not be read, x1";
                    return 1f;
                }
                if (!(slide >= usual - SlideOff && slide <= usual + SlideOff))
                {
                    why = $"the landing slide time (act+0x{t.SlideTime:X}) is not the game's {usual:0.0} s: x1 for this motion";
                    note = true;
                    return 1f;
                }
                if (!(active - _b5Start >= slide + SlideMargin)) { why = "the landing slide is still running"; return 1f; }
            }
            why = null;
            return speed;
        }

        private float _b5Start = float.NaN;   // action game time (act+0x8) when the settle motion started

        private void MotionChanged(double now, uint mot, float fr, float mx)
        {
            _b5Start = mot == Settle || mot == SettleNear ? _curActive : float.NaN;   // _curActive was updated from act+0x8 just before this call
            if (_mot != 0xFFFFFFFF && _motions.Count < 16)
                _motions.Add($"0x{_mot:X} {now - _motSince:0.000} s{(_motTopSpeed > 1f ? $" x{_motTopSpeed:0.##}" : "")} (frame {_motFrame:0.#}/{_motMax:0})");
            Write($"  motion 0x{mot:X} at +{now - _curSince:0.000} s (frame {fr:0.#}/{mx:0})" +
                  (_mot != 0xFFFFFFFF ? $", after 0x{_mot:X} ran {now - _motSince:0.000} s (frame {_motFrame:0.#}/{_motMax:0})" : ""));
            _mot = mot;
            _motSince = now;
            _motFrame = float.IsNaN(fr) ? 0f : fr;
            _motMax = float.IsNaN(mx) ? 0f : mx;
            _motTopSpeed = 1f;   // raised again below in TravelFrame while a hold stays on this motion
        }

        private void EndAction(double now, string next, string how)
        {
            var t = _cur;
            if (t == null) return;
            if (_mot != 0xFFFFFFFF && _motions.Count < 16)
                _motions.Add($"0x{_mot:X} {now - _motSince:0.000} s{(_motTopSpeed > 1f ? $" x{_motTopSpeed:0.##}" : "")} (frame {_motFrame:0.#}/{_motMax:0}, at the end)");
            double ran = now - _curSince;
            string key = $"{_cs}:{_ci} {_curName}";
            Write($"END {key} ran {ran:0.000} s (game {_curActive:0.000} s, {_frame - _curFrame0} frames) -> {next} ({how}); " +
                  $"speed raised {_raisedSec:0.000} s / {_raisedFrames} frames in {_locks} hold(s)" +
                  (_capped ? ", stopped by the safety limit" : "") + (_handsOff ? ", left alone (another plugin's hold)" : "") +
                  $"; motions: {(_motions.Count > 0 ? string.Join(", ", _motions) : "-")}" +
                  (_states.Count > 0 ? $"; states: {string.Join(" ", _states)}" : ""));
            (int n, double sum, double min, double max, double raised) st = _stats.TryGetValue(key, out var x) ? x : (0, 0.0, double.MaxValue, 0.0, 0.0);
            st = (st.n + 1, st.sum + ran, Math.Min(st.min, ran), Math.Max(st.max, ran), st.raised + _raisedSec);
            _stats[key] = st;
            Write($"STATS {key}: {st.n} runs, mean {st.sum / st.n:0.000} s, min {st.min:0.000} s, max {st.max:0.000} s, speed raised {st.raised / st.n:0.000} s on average");
            _cur = null;
        }

        private void WriteStats(string when)
        {
            Write($"SUMMARY ({when}): travel actions {_nActions}, holds {_nLocks}, update errors {_updateErrors}, timer errors {_timerErrors}, " +
                  $"OnPlayerAction errors {_actionErrors}");
            foreach (var kv in _stats)
                Write($"STATS {kv.Key}: {kv.Value.n} runs, mean {kv.Value.sum / kv.Value.n:0.000} s, min {kv.Value.min:0.000} s, max {kv.Value.max:0.000} s, " +
                      $"speed raised {kv.Value.raised / kv.Value.n:0.000} s on average");
        }

        // ---------- the speed hold ----------
        // SharpPluginLoader 2.0: LockSpeed puts the layer in a list whose speed is written on every animation update;
        // UnlockSpeed only takes it out of the list and leaves the last speed in place, so the speed is also set back here.
        private static float? Held(long layer) => layer == 0 ? null : new AnimationLayerComponent((nint)layer).LockedSpeed;

        // the speed to write back after a hold: the speed seen before the hold when it looks normal, otherwise 1
        private float BackSpeed() => _savedSpeed >= 0.9f && _savedSpeed <= 1.1f ? _savedSpeed : 1f;

        private void Lock(long layer, double now, float speed, uint mot)
        {
            try
            {
                float before = F(layer + 0x11C, 1f);
                new AnimationLayerComponent((nint)layer).LockSpeed(speed);
                _savedSpeed = float.IsNaN(before) ? 1f : before;
                _locked = true;
                _lockedLayer = layer;
                _lockedSpeed = speed;
                _lockedMot = mot;
                _lockAt = now;
                _lockFrames = 0;
                _locks++;
                _nLocks++;
                Write($"  LOCK x{speed:0.##} on motion 0x{mot:X} at +{now - _curSince:0.000} s (frame {F(layer + 0x10C):0.#}, speed before {_savedSpeed:0.###})");
            }
            catch (Exception e)
            {
                _handsOff = true;
                Write($"  speed lock failed: {e.Message}");
            }
        }

        // liveLayer = the master player's layer read this frame (0 when unknown); the speed is written back only to it
        private void Unlock(long liveLayer, double now, string why)
        {
            if (!_locked) return;
            _locked = false;
            float back = BackSpeed();
            string done;
            try
            {
                float? held = Held(_lockedLayer);
                if (held.HasValue && held.Value == _lockedSpeed)
                {
                    // removes only the entry in SharpPluginLoader's list (no game memory is touched), so it is safe
                    // even when the player is gone
                    new AnimationLayerComponent((nint)_lockedLayer).UnlockSpeed();
                    if (liveLayer != 0 && liveLayer == _lockedLayer && TryRead<float>(liveLayer + 0x11C, out _))
                    {
                        new AnimationLayerComponent((nint)liveLayer).Speed = back;
                        done = $"speed set to {back:0.###}";
                    }
                    else done = "hold removed; speed not written (player or layer changed)";
                }
                else done = held.HasValue ? $"the hold is now x{held.Value:0.##} from another plugin; left alone" : "the hold was already removed by another plugin";
            }
            catch (Exception e) { done = "failed: " + e.Message; }
            double d = now - _lockAt;
            _raisedSec += d;
            _raisedFrames += _lockFrames;
            _lockedLayer = 0;
            Write($"  UNLOCK{(_cur != null ? $" at +{now - _curSince:0.000} s" : "")} ({why}): {done}; held {d:0.000} s, {_lockFrames} frames");
        }

        // ---------- the tent's fades (TentSpeed) ----------
        private const long RvaFade = 0x500DED0, RvaFadeDti = 0x500DED8;   // sFade* and its DTI
        private const int FadeMode = 0x38 + 0x1C, FadeLeft = 0x38 + 0x2C; // the first work; length in / out follow the time left
        private const float FadeFloor = 0.1f;
        private int _fadeErrors, _fadeSeen;    // _fadeSeen: the mode of the last frame
        private float _fadeWrote = float.NaN;  // the length written for the fade that is running now
        private string _fadeNote;

        // the lengths that the game gives the tent's own fades, per action (out: 0.5 going in, 2 coming out; in: 1 and 2)
        private static bool TentLength(int id, bool fadeOut, float s) => id switch
        {
            615 => fadeOut ? s == 0.5f : s == 1f,
            616 => fadeOut ? s == 2f : s == 1f || s == 2f,
            617 => !fadeOut && s == 2f,
            _ => false
        };

        private void TentFade()
        {
            if (_cs != 1 || _ci < 615 || _ci > 617 || _curName != (_ci == 615 ? "Common::TENT_IN" : _ci == 616 ? "Common::TENT" : "Common::TENT_OUT"))
            {
                _fadeSeen = 0;
                _fadeWrote = float.NaN;
                return;
            }
            long f = P(_exe + RvaFade);
            int mode = f != 0 ? B(f + FadeMode, 0) : 0;
            if (mode != _fadeSeen) { _fadeSeen = mode; _fadeWrote = float.NaN; }
            if (mode != 1 && mode != 3) return;
            bool fadeOut = mode == 1;
            float left = F(f + FadeLeft), len = F(f + FadeLeft + (fadeOut ? 8 : 4)), other = F(f + FadeLeft + (fadeOut ? 4 : 8)), hold = F(f + FadeLeft + 0xC);
            if (len == _fadeWrote || !TentLength(_ci, fadeOut, len) || other != 0f || hold != 0f || !(left > 0f && left <= len)) return;
            float speed = SpeedOf(Group.Tent);
            if (!_config.Enabled || speed <= 1f) return;
            float want = Math.Max(FadeFloor, len / speed);
            if (want >= len) return;
            long dti = DtiOf(P(f));
            string why = null;
            if (dti != _exe + RvaFadeDti || Cstr(Raw(dti + 8), 16) != "sFade") why = "the object is not sFade";
            else WritableData(f + FadeLeft, 12, out why);
            if (why != null)
            {
                if (why != _fadeNote) { _fadeNote = why; Write($"TENT fade not changed: {why}"); }
                return;
            }
            // time left, length in, length out: written in one go
            float* v = stackalloc float[3];
            v[0] = left * (want / len);
            v[1] = fadeOut ? 0f : want;
            v[2] = fadeOut ? want : 0f;
            _fadeWrote = want;
            bool ok = B(f + FadeMode, 0) == mode && WriteProcessMemory(Self, new IntPtr(f + FadeLeft), v, 12, out var n) && n == 12;
            Write($"TENT fade-{(fadeOut ? "out" : "in")} {len:0.##} s -> {want:0.###} s in {_curName} (time left {left:0.###} -> {v[0]:0.###}){(ok ? "" : " FAILED")}");
        }

        // ---------- the timers in rPlayerParam (ShortTimers; the faint and tent timers go with FaintSpeed and TentSpeed) ----------
        private sealed class TimerField
        {
            public int Off;
            public string Name, Setting;
            public bool MustBePositive;       // 0x1B30: the GO only counts it down while it is above 0
            public float Default;
            public bool PerSpeed;             // not a ShortTimers field: the game's value divided by the speed of the group G
            public Group G;
            public float Floor = TimerFloor;  // PerSpeed: never written below this
            public float Want = float.NaN;    // the value to write (from the config, at least TimerFloor; PerSpeed: worked out in Apply)
            public float WroteSpeed;          // PerSpeed: the speed that Wrote was worked out with
            public float Orig = float.NaN;    // the game's value before TravelQuick wrote (NaN = not written now)
            public float Wrote = float.NaN;   // the value TravelQuick wrote (NaN = not written now)
            public int Changes;               // per object: times the field changed under TravelQuick's value
            public bool HandsOff;             // per object: left alone (changed too often by someone else, or a write failed)
            public string Note;               // the last "not written" reason logged
        }
        private readonly TimerField[] _timers =
        {
            new TimerField { Off = 0x1B30, Name = "GO delay",        Setting = "GoDelay",       Default = 0.05f, MustBePositive = true },
            new TimerField { Off = 0x1B34, Name = "GO fade-out",     Setting = "GoFadeOut",     Default = 0.15f },
            new TimerField { Off = 0x1B38, Name = "land black hold", Setting = "LandBlackHold", Default = 0.05f },
            new TimerField { Off = 0x1B3C, Name = "fade-in",         Setting = "FadeIn",        Default = 0.3f },
            new TimerField { Off = 0x2044, Name = "far GO fade-out", Setting = "FarGoFadeOut",  Default = 0.15f },
            new TimerField { Off = 0x2048, Name = "far GO hold",     Setting = "FarGoHold",     Default = 0.05f },
            new TimerField { Off = 0x204C, Name = "far GO fade-in",  Setting = "FarGoFadeIn",   Default = 0.3f },
            // below 0.2 s the picture would just cut to black; the tent wait keeps a few frames of the walk
            new TimerField { Off = 0x1434, Name = "faint fade-out",  Setting = "FaintSpeed", PerSpeed = true, G = Group.Faint, Floor = 0.2f, MustBePositive = true },
            new TimerField { Off = 0x3F24, Name = "tent wait",       Setting = "TentSpeed",  PerSpeed = true, G = Group.Tent,  Floor = 0.1f, MustBePositive = true },
        };
        private const int TimerFirst = 0x1434, TimerEnd = 0x3F28;   // the byte range the writes may touch
        private readonly object _timerLock = new();
        private long _rpp;                                           // the object the values in _timers belong to
        private long _rppSince;                                      // frame (OnUpdate count) when _rpp was set
        private const int SettleFrames = 60;
        private string _paramNote;                                   // the last "cannot write" reason logged
        private bool _unloaded;
        private long _lastUpdateMs;
        private System.Threading.Timer _watchdog;
        // objects that were written and then replaced at [exe+0x5011F58]: never written again, remembered in case they come back
        private readonly Dictionary<long, (float[] orig, float[] wrote, float[] speed)> _stash = new();

        private bool AnyWritten()
        {
            foreach (var t in _timers) if (!float.IsNaN(t.Wrote)) return true;
            return false;
        }

        private string TimerValues()
        {
            long r = _rpp;
            if (r == 0) return " (no rPlayerParam)";
            var sb = new StringBuilder();
            foreach (var t in _timers) sb.Append($" {t.Off:X}={F(r + t.Off):0.###}");
            return sb.ToString();
        }

        private void TimerNote(TimerField t, string note)
        {
            if (note == t.Note) return;
            t.Note = note;
            Write($"TIMERS: +0x{t.Off:X} [{t.Name}] {note}");
        }

        // every OnUpdate: follow [exe+0x5011F58], write the short values or write the game's values back
        private void TimersFrame()
        {
            lock (_timerLock)
            {
                if (_unloaded) return;
                long r = P(_exe + RvaParam);
                if (r != _rpp) PointerChanged(r);
                if (r == 0) return;
                // fields whose setting was switched off, or whose speed was changed, get the game's value back first
                bool back = false, any = false;
                foreach (var t in _timers)
                {
                    bool on = On(t);
                    any |= on;
                    back |= !float.IsNaN(t.Wrote) && Stale(t, on);
                }
                if (back) Restore(r, _config.Enabled ? "a setting was switched off or changed" : "Enabled is false", staleOnly: true);
                if (!any) return;
                // a new object is first left alone for SettleFrames, so a resource that is still being filled is not written
                if (_frame - _rppSince < SettleFrames) return;
                Apply(r);
            }
        }

        private bool On(TimerField t) => _config.Enabled && (t.PerSpeed ? SpeedOf(t.G) > 1f : _config.ShortTimers);
        private bool Stale(TimerField t, bool on) => !on || (t.PerSpeed && t.WroteSpeed != SpeedOf(t.G));

        private void PointerChanged(long r)
        {
            if (_rpp != 0 && AnyWritten())
            {
                if (_stash.Count >= 8) _stash.Clear();
                var o = new float[_timers.Length];
                var w = new float[_timers.Length];
                var s = new float[_timers.Length];
                for (int i = 0; i < _timers.Length; i++) { o[i] = _timers[i].Orig; w[i] = _timers[i].Wrote; s[i] = _timers[i].WroteSpeed; }
                _stash[_rpp] = (o, w, s);
                Write($"TIMERS: [exe+0x5011F58] moved from 0x{_rpp:X} to 0x{r:X} (resource reloaded?); the old object is not written " +
                      "any more (it may be freed), its values are remembered in case it comes back");
            }
            else Write($"TIMERS: rPlayerParam {(r != 0 ? $"at 0x{r:X}" : "gone")}{(_rpp != 0 ? $" (was 0x{_rpp:X})" : "")}");
            foreach (var t in _timers) { t.Orig = float.NaN; t.Wrote = float.NaN; t.Changes = 0; t.HandsOff = false; t.Note = null; }
            _paramNote = null;
            if (r != 0 && _stash.TryGetValue(r, out var old))
            {
                for (int i = 0; i < _timers.Length; i++) { _timers[i].Orig = old.orig[i]; _timers[i].Wrote = old.wrote[i]; _timers[i].WroteSpeed = old.speed[i]; }
                _stash.Remove(r);
                Write($"TIMERS: 0x{r:X} was written by TravelQuick before; the game's values remembered for it are used again");
            }
            _rpp = r;
            _rppSince = _frame;
        }

        private void Apply(long r)
        {
            List<(TimerField t, float cur)> todo = null;
            foreach (var t in _timers)
            {
                if (t.HandsOff || !On(t)) continue;
                float cur = F(r + t.Off);
                if (!float.IsNaN(t.Wrote))
                {
                    if (cur == t.Wrote) continue;   // still TravelQuick's value
                    t.Changes++;
                    Write($"TIMERS: +0x{t.Off:X} [{t.Name}] changed from TravelQuick's {t.Wrote:0.###} to {cur:0.###} " +
                          "(the resource was reloaded, or another mod wrote it); taken as the game's value");
                    t.Orig = float.NaN;
                    t.Wrote = float.NaN;
                    if (t.Changes > MaxTimerChanges)
                    {
                        t.HandsOff = true;
                        Write($"TIMERS: +0x{t.Off:X} [{t.Name}] changed {t.Changes} times; left alone on this object from now on");
                        continue;
                    }
                }
                bool time = !float.IsNaN(cur) && !float.IsInfinity(cur) && cur < 10f && (t.MustBePositive ? cur > 0f : cur >= 0f);
                if (!time) { TimerNote(t, $"the game's value {cur} does not look like a time ({(t.MustBePositive ? "0 < v < 10" : "0 <= v < 10")}); not written"); continue; }
                if (t.PerSpeed) t.Want = Math.Max(t.Floor, cur / SpeedOf(t.G));
                if (t.Want >= cur) { TimerNote(t, $"{t.Setting} {t.Want:0.###} is not shorter than the game's value {cur:0.###}; left as it is"); continue; }
                (todo ??= new List<(TimerField, float)>()).Add((t, cur));
            }
            if (todo == null) return;
            if (!CanWrite(r, out string why))
            {
                if (why != _paramNote) { _paramNote = why; Write($"TIMERS: not written: {why}"); }
                return;
            }
            _paramNote = null;
            var sb = new StringBuilder($"TIMERS written to rPlayerParam 0x{r:X}:");
            foreach (var (t, cur) in todo)
            {
                if (WriteFloat(r + t.Off, t.Want))
                {
                    t.Orig = cur;
                    t.Wrote = t.Want;
                    if (t.PerSpeed) t.WroteSpeed = SpeedOf(t.G);
                    t.Note = null;
                    sb.Append($" {t.Off:X} {cur:0.###} -> {t.Want:0.###} [{t.Name}];");
                }
                else
                {
                    t.HandsOff = true;
                    sb.Append($" {t.Off:X} write FAILED, left alone [{t.Name}];");
                }
            }
            Write(sb.ToString());
        }

        // writes the game's values back where the field still holds TravelQuick's value; r must be the current [exe+0x5011F58]
        // (staleOnly: only the fields whose setting is off or was changed)
        private void Restore(long r, string why, bool staleOnly = false)
        {
            var back = new List<TimerField>();
            var sb = new StringBuilder();
            foreach (var t in _timers)
            {
                if (float.IsNaN(t.Wrote) || (staleOnly && !Stale(t, On(t)))) continue;
                float cur = F(r + t.Off);
                if (cur == t.Wrote) back.Add(t);
                else sb.Append($" {t.Off:X} is {cur:0.###} now, not TravelQuick's {t.Wrote:0.###}: left as it is [{t.Name}];");
            }
            if (back.Count > 0)
            {
                if (CanWrite(r, out string whyNot))
                {
                    foreach (var t in back)
                        sb.Append(WriteFloat(r + t.Off, t.Orig) ? $" {t.Off:X} {t.Wrote:0.###} -> {t.Orig:0.###} [{t.Name}];" : $" {t.Off:X} write FAILED [{t.Name}];");
                }
                else sb.Append($" not written back: {whyNot}");
            }
            foreach (var t in _timers)
                if (!staleOnly || Stale(t, On(t))) { t.Orig = float.NaN; t.Wrote = float.NaN; t.Note = null; }
            Write($"TIMERS back to the game's values ({why}):{sb}");
        }

        // all checks before any write to rPlayerParam
        private bool CanWrite(long r, out string why)
        {
            if (r == 0 || r != P(_exe + RvaParam)) { why = $"0x{r:X} is not [exe+0x5011F58] any more"; return false; }
            if (r + TimerEnd > _exe && r < _exeEnd) { why = $"0x{r:X} is inside the exe image"; return false; }
            long vt = P(r);
            long dti = DtiOf(vt);
            // (no ClassName cache here: this may run on the watchdog thread)
            if (dti != _exe + RvaParamDti) { why = $"0x{r:X} is not rPlayerParam (class {(dti != 0 ? Cstr(Raw(dti + 8), 96) ?? "?" : "-")})"; return false; }
            string name = Cstr(Raw(dti + 8), 32);
            if (name != "rPlayerParam") { why = $"the DTI name at exe+0x{RvaParamDti:X} is {name ?? "-"}, not rPlayerParam"; return false; }
            if (!WritableData(r + TimerFirst, TimerEnd - TimerFirst, out why)) return false;
            why = null;
            return true;
        }

        // committed, PAGE_READWRITE (no guard / no-cache bits), not part of an image (VirtualQuery, every page of the range)
        private bool WritableData(long a, int len, out string why)
        {
            byte* mbi = stackalloc byte[48];   // MEMORY_BASIC_INFORMATION (x64): State +32, Protect +36, Type +40
            for (long p = a & ~0xFFFL; p < a + len; p += 0x1000)
            {
                if (VirtualQuery(new IntPtr(p), mbi, 48) < 48) { why = $"VirtualQuery failed at 0x{p:X}"; return false; }
                uint state = *(uint*)(mbi + 32), protect = *(uint*)(mbi + 36), type = *(uint*)(mbi + 40);
                if (state != 0x1000 || protect != 0x04 || type == 0x1000000)
                {
                    why = $"the page 0x{p:X} is not plain committed read-write data (state 0x{state:X}, protect 0x{protect:X}, type 0x{type:X})";
                    return false;
                }
            }
            why = null;
            return true;
        }

        private bool WriteFloat(long a, float v)
        {
            if ((a & 3) != 0 || (a + 4 > _exe && a < _exeEnd)) return false;
            float x = v;
            if (!WriteProcessMemory(Self, new IntPtr(a), &x, 4, out var n) || n != 4) return false;
            return TryRead(a, out float check) && check == v;
        }

        // the plugin's events were stopped (no OnUpdate for 5 s): write the game's values back; OnUpdate writes them again
        private void Watchdog(object state)
        {
            try
            {
                if (!_memOk || _config == null) return;
                if (_clock.ElapsedMilliseconds - Interlocked.Read(ref _lastUpdateMs) < WatchdogMs) return;
                lock (_timerLock)
                {
                    if (_unloaded || !AnyWritten()) return;
                    long r = P(_exe + RvaParam);
                    if (r == 0 || r != _rpp) return;   // a moved object is handled by OnUpdate when it runs again
                    Restore(r, $"no OnUpdate for {WatchdogMs / 1000} s (were the plugin's events stopped?); written again when OnUpdate runs");
                }
            }
            catch { }
        }
    }
}
