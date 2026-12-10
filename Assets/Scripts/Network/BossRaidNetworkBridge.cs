using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using ShadowFight2D.Audio;
using ShadowFight2D.Fighters;
using ShadowFight2D.Raid;
using ShadowFight2D.Story;
using ShadowFight2D.VFX;

namespace ShadowFight2D.Network
{
    /// <summary>
    /// Host-Authoritative VFX, SFX, and Persistent World Entity Visual Proxy bridge for Co-op Boss Raid.
    /// Ensures every Client & Spectator sees 100% of Boss Telegraphs, Lasers, Beams, Debris, Craters,
    /// Damage Numbers, Signature SFX, and Persistent Boss Entities (4 Ancient Pillars with HP bar,
    /// Astral Twin with HP bar, Forge Lava Zones, Cyber Laser Walls, Imperial Swords, Heal Orbs,
    /// Wormhole Portals, Bloodmoon Swords, Gravity Anomalies, Event Horizons) with zero desync.
    /// Client proxies are purely cosmetic (zero colliders, zero damage logic).
    /// </summary>
    public static class BossRaidNetworkBridge
    {
        private class ClientEntityProxy
        {
            public GameObject root;
            public byte kind;
            public Transform hpFill;
            public SpriteRenderer mainSr;
        }

        public static bool IsSuppressingBroadcast { get; private set; } = false;

        public static bool CanHostBroadcast =>
            !IsSuppressingBroadcast
            && NetworkServer.active
            && ShadowNetworkManager.Instance != null
            && ShadowNetworkManager.Instance.IsNetworkActive
            && (
                (ShadowNetworkManager.Instance.isBossRaidNetworkSession && BossRaidManager.IsRaidActiveGlobal)
                || (!ShadowNetworkManager.Instance.isBossRaidNetworkSession
                    && (UI.FightHUD.Instance == null
                        || UI.FightHUD.Instance.matchState == Core.MatchState.Fighting
                        || UI.FightHUD.Instance.matchState == Core.MatchState.RoundIntro))
            );

        private static readonly Dictionary<int, ClientEntityProxy> _clientProxies = new Dictionary<int, ClientEntityProxy>();
        private static readonly HashSet<int> _seenIdsScratch = new HashSet<int>();
        private static readonly List<int> _staleIdsScratch = new List<int>();
        private static readonly List<RaidWorldEntityNet> _snapshotScratch = new List<RaidWorldEntityNet>(32);

        public static int ActiveClientProxyCount
        {
            get
            {
                int count = 0;
                foreach (var kv in _clientProxies)
                {
                    if (kv.Value != null && kv.Value.root != null) count++;
                }
                return count;
            }
        }

        // =========================================================================
        // HOST -> CLIENT VFX & SFX EVENT BROADCAST
        // =========================================================================

        public readonly struct VfxBroadcastScope : IDisposable
        {
            private readonly bool _entered;
            public VfxBroadcastScope(bool entered) { _entered = entered; }
            public void Dispose()
            {
                if (_entered) IsSuppressingBroadcast = false;
            }
        }

        public static VfxBroadcastScope BroadcastVfxScoped(RaidVfxEventMsg msg, int channelId = Channels.Reliable)
        {
            if (!CanHostBroadcast) return default;
            NetworkServer.SendToAll(msg, channelId);
            IsSuppressingBroadcast = true;
            return new VfxBroadcastScope(true);
        }

        public static void BroadcastVfx(RaidVfxEventMsg msg, int channelId = Channels.Reliable)
        {
            if (!CanHostBroadcast) return;
            NetworkServer.SendToAll(msg, channelId);
        }

        public static void BroadcastSound(SoundType sound, float volume, float pitch)
        {
            if (!CanHostBroadcast) return;
            if (sound == SoundType.MenuClick || sound == SoundType.TypewriterTick) return;
            NetworkServer.SendToAll(new RaidSoundEventMsg
            {
                soundType = (int)sound,
                volume = volume,
                pitch = pitch
            });
        }

        public static void ApplySoundEvent(RaidSoundEventMsg msg)
        {
            IsSuppressingBroadcast = true;
            try
            {
                ProceduralAudio.Play((SoundType)msg.soundType, msg.volume, msg.pitch);
            }
            finally
            {
                IsSuppressingBroadcast = false;
            }
        }

        public static void ApplyVfxEvent(RaidVfxEventMsg msg)
        {
            if (ShadowVFXManager.Instance == null) return;

            IsSuppressingBroadcast = true;
            try
            {
                ShadowVFXManager vfx = ShadowVFXManager.Instance;
                Vector3 pA = new Vector3(msg.posA.x, msg.posA.y, 0f);
                Vector3 pB = new Vector3(msg.posB.x, msg.posB.y, 0f);

                switch (msg.vfxKind)
                {
                    case RaidVfxKind.TelegraphZone:
                        vfx.SpawnTelegraphZone(pA, msg.posB, msg.color, msg.param1 > 0f ? msg.param1 : 0.55f);
                        break;
                    case RaidVfxKind.TelegraphCircle:
                        vfx.SpawnTelegraphCircle(pA, msg.param1, msg.color, msg.param2 > 0f ? msg.param2 : 0.6f);
                        break;
                    case RaidVfxKind.CyberScanBeam:
                        vfx.SpawnCyberScanBeam(pA, pB, msg.param1 > 0f ? msg.param1 : 0.35f);
                        break;
                    case RaidVfxKind.CyberLaserGridBlast:
                        vfx.SpawnCyberLaserGridBlast(pA, msg.param1 > 0f ? msg.param1 : 2.0f);
                        break;
                    case RaidVfxKind.ImperialJudgmentBeam:
                        vfx.SpawnImperialJudgmentBeam(pA, msg.intParam != 0 ? msg.intParam : 1, msg.param1 > 0f ? msg.param1 : 14.5f, msg.param2 > 0f ? msg.param2 : 0.42f);
                        break;
                    case RaidVfxKind.ChaosRiftSlashLine:
                        vfx.SpawnChaosRiftSlashLine(pA, pB, msg.param1 > 0f ? msg.param1 : 0.45f);
                        break;
                    case RaidVfxKind.ChaosVoidExplosion:
                        vfx.SpawnChaosVoidExplosion(pA, msg.param1 > 0f ? msg.param1 : 11.0f);
                        break;
                    case RaidVfxKind.VoidEclipseHalo:
                        vfx.SpawnVoidEclipseHalo(pA, msg.param1 > 0f ? msg.param1 : 0.75f);
                        break;
                    case RaidVfxKind.WindTornado:
                        vfx.SpawnWindTornado(pA, msg.param1 > 0f ? msg.param1 : 5.4f, msg.param2 > 0f ? msg.param2 : 0.52f);
                        break;
                    case RaidVfxKind.WindLandingRing:
                        vfx.SpawnWindLandingRing(pA, msg.param1 > 0f ? msg.param1 : 2.6f);
                        break;
                    case RaidVfxKind.WindTempestFinisher:
                        vfx.SpawnWindTempestFinisher(pA, msg.param1 > 0f ? msg.param1 : 3.8f);
                        break;
                    case RaidVfxKind.BloodmoonSmokeSwirl:
                        vfx.SpawnBloodmoonSmokeSwirl(pA, msg.param1 > 0f ? msg.param1 : 1.6f);
                        break;
                    case RaidVfxKind.ForgeLavaBurst:
                        vfx.SpawnForgeLavaBurst(pA, msg.param1 > 0f ? msg.param1 : 2.4f);
                        break;
                    case RaidVfxKind.RoyalDecreePulse:
                        vfx.SpawnRoyalDecreePulse(pA, msg.color, msg.param1 > 0f ? msg.param1 : 4.5f);
                        break;
                    case RaidVfxKind.BossAuraPulse:
                        vfx.SpawnBossAuraPulse(pA, msg.color, msg.param1 > 0f ? msg.param1 : 4.2f, msg.param2 > 0f ? msg.param2 : 0.42f);
                        break;
                    case RaidVfxKind.SpaceCrackPulse:
                        vfx.SpawnSpaceCrackPulse(pA, msg.param1);
                        break;
                    case RaidVfxKind.BattleDebrisBurst:
                        vfx.SpawnBattleDebrisBurst(pA, (BattleDebrisTheme)msg.intParam, Mathf.Clamp(Mathf.RoundToInt(msg.param1), 3, 20), msg.param2 > 0f ? msg.param2 : 9.0f);
                        break;
                    case RaidVfxKind.FloorCrater:
                        vfx.SpawnFloorCrater(pA, (BattleDebrisTheme)msg.intParam, msg.param1 > 0f ? msg.param1 : 3.2f, msg.param2 > 0f ? msg.param2 : 4.5f);
                        break;
                    case RaidVfxKind.DamageNumber:
                        vfx.SpawnDamageNumber(pA, msg.intParam, msg.flag, msg.param1 > 0.5f);
                        break;
                    case RaidVfxKind.StatusText:
                        if (!string.IsNullOrEmpty(msg.text))
                            vfx.SpawnStatusText(pA, msg.text, msg.color);
                        break;
                    case RaidVfxKind.Shockwave:
                        vfx.SpawnShockwave(pA, msg.color, msg.param1 > 0f ? msg.param1 : 2.5f, msg.param2 > 0f ? msg.param2 : 0.25f);
                        break;
                    case RaidVfxKind.HealBurst:
                        vfx.SpawnHealBurst(pA, msg.color, msg.param1 > 0f ? msg.param1 : 1.6f);
                        break;
                    case RaidVfxKind.MultiLayerBeam:
                        vfx.SpawnMultiLayerBeam(pA, msg.intParam != 0 ? msg.intParam : 1, msg.color, msg.param1 > 0f ? msg.param1 : 0.35f);
                        break;
                    case RaidVfxKind.TriRealmWeaponSlash:
                        vfx.SpawnTriRealmWeaponSlash(pA, msg.intParam != 0 ? msg.intParam : 1, msg.param1, msg.param2 > 0f ? msg.param2 : 2.7f);
                        break;
                    case RaidVfxKind.WindFlightTelegraph:
                        vfx.SpawnTelegraphCircle(pA, 1.8f, new Color(0.31f, 0.89f, 0.93f), msg.param1 > 0f ? msg.param1 : 0.4f);
                        break;
                    case RaidVfxKind.VerticalMagmaTelegraph:
                        vfx.SpawnVerticalMagmaTelegraph(pA, msg.posB.y > 0f ? msg.posB.y : 8.5f, msg.posB.x > 0f ? msg.posB.x : 2.0f, msg.param1 > 0f ? msg.param1 : 0.45f);
                        break;
                    case RaidVfxKind.ForgeMagmaGeyser:
                        vfx.SpawnForgeMagmaGeyser(pA, msg.posB.y > 0f ? msg.posB.y : 8.5f, msg.posB.x > 0f ? msg.posB.x : 2.1f, msg.param1 > 0f ? msg.param1 : 0.65f);
                        break;
                    case RaidVfxKind.SlashArc:
                        vfx.SpawnSlashArc(pA, msg.intParam != 0 ? msg.intParam : 1, msg.posB.x, msg.color, msg.param1 > 0f ? msg.param1 : 1.6f, msg.param2 > 0f ? msg.param2 : 0.18f, Mathf.Abs(msg.posB.y) > 0.01f ? msg.posB.y : 45f);
                        break;
                    case RaidVfxKind.CrossSlash:
                        vfx.SpawnCrossSlash(pA, msg.intParam != 0 ? msg.intParam : 1, msg.color, msg.param1 > 0f ? msg.param1 : 2.4f, msg.param2 > 0f ? msg.param2 : 0.28f);
                        break;
                    case RaidVfxKind.ImpactFlash:
                        vfx.SpawnImpactFlash(pA, msg.color, msg.param1 > 0f ? msg.param1 : 2.2f);
                        break;
                    case RaidVfxKind.HitSparks:
                        vfx.SpawnHitSparks(pA, msg.color, msg.intParam > 0 ? msg.intParam : 8);
                        break;
                    case RaidVfxKind.EnergyPillar:
                        vfx.SpawnEnergyPillar(pA, msg.color, msg.param1 > 0f ? msg.param1 : 6f, msg.param2 > 0f ? msg.param2 : 0.45f);
                        break;
                    case RaidVfxKind.LightningStrike:
                        vfx.SpawnLightningStrike(pA, msg.color, msg.param1 > 0f ? msg.param1 : 0.22f);
                        break;
                    case RaidVfxKind.FireBurst:
                        vfx.SpawnFireBurst(pA, msg.color, msg.intParam > 0 ? msg.intParam : 8, msg.param1 > 0f ? msg.param1 : 1f);
                        break;
                    case RaidVfxKind.SkillChargingSigil:
                        vfx.SpawnSkillChargingSigil(pA, msg.color, msg.param1 > 0f ? msg.param1 : 0.4f);
                        break;
                    case RaidVfxKind.EnergyConvergence:
                        vfx.SpawnEnergyConvergence(pA, msg.color, msg.intParam > 0 ? msg.intParam : 8);
                        break;
                    case RaidVfxKind.ShieldBarrier:
                        vfx.SpawnShieldBarrier(pA, msg.color, msg.param1 > 0f ? msg.param1 : 0.85f);
                        break;
                    case RaidVfxKind.Afterimage:
                        vfx.SpawnAfterimage(pA, Quaternion.Euler(0f, 0f, msg.param2), new Vector3(msg.posB.x != 0f ? msg.posB.x : 1f, msg.posB.y != 0f ? msg.posB.y : 1f, 1f), msg.color, msg.param1 > 0f ? msg.param1 : 0.25f);
                        break;
                    case RaidVfxKind.GroundDebris:
                        vfx.SpawnGroundDebris(pA, msg.color, msg.intParam > 0 ? msg.intParam : 10);
                        break;
                    case RaidVfxKind.DustCloud:
                        vfx.SpawnDustCloud(pA, msg.color, msg.intParam > 0 ? msg.intParam : 5);
                        break;
                    case RaidVfxKind.TeleportEffect:
                        vfx.SpawnTeleportEffect(pA, msg.color);
                        break;
                    case RaidVfxKind.WindLeavesBurst:
                        vfx.SpawnWindLeavesBurst(pA, msg.intParam > 0 ? msg.intParam : 8, msg.color);
                        break;
                    case RaidVfxKind.BloodSiphonStream:
                        vfx.SpawnBloodSiphonStream(pA, pB);
                        break;
                    case RaidVfxKind.ArmorDeflectSparks:
                        vfx.SpawnArmorDeflectSparks(pA);
                        break;
                    case RaidVfxKind.DigitalShards:
                        vfx.SpawnDigitalShards(pA, msg.color, msg.intParam > 0 ? msg.intParam : 10);
                        break;
                    case RaidVfxKind.CyberTitanMorphBurst:
                        vfx.SpawnCyberTitanMorphBurst(pA, msg.param1 > 0f ? msg.param1 : 0.65f);
                        break;
                    case RaidVfxKind.CosmicStarBurst:
                        vfx.SpawnCosmicStarBurst(pA, msg.color, msg.intParam > 0 ? msg.intParam : 10, msg.param1 > 0f ? msg.param1 : 2.0f);
                        break;
                }
            }
            finally
            {
                IsSuppressingBroadcast = false;
            }
        }

        // =========================================================================
        // HOST -> CLIENT ~10Hz PERSISTENT WORLD ENTITY VISUAL PROXIES
        // =========================================================================

        public static RaidWorldEntitySyncMsg BuildWorldEntitySyncMsg()
        {
            _snapshotScratch.Clear();
            StoryTargetRegistry.AppendAllRaidEntitySnapshots(_snapshotScratch);
            StoryHealOrb.AppendRaidEntitySnapshots(_snapshotScratch);

            // Sync all active flying CombatProjectiles (Hadoken, Arrows, Wind Blades, Cyber Waves, Celestial Rings)
            var projs = Combat.CombatProjectile.ActiveProjectiles;
            for (int i = projs.Count - 1; i >= 0; i--)
            {
                var p = projs[i];
                if (p == null)
                {
                    projs.RemoveAt(i);
                    continue;
                }
                Color32 c32 = p.trailColor;
                int packedRgb = (c32.r << 16) | (c32.g << 8) | c32.b;
                _snapshotScratch.Add(new RaidWorldEntityNet
                {
                    entityId = p.NetworkEntityId,
                    kind = RaidWorldEntityKind.CombatProjectile,
                    position = p.transform.position,
                    rotZ = p.transform.eulerAngles.z,
                    radius = Mathf.Max(0.28f, p.hitRadius),
                    hp = packedRgb,
                    maxHp = 0,
                    flags = (byte)(p.isPiercing ? 1 : 0)
                });
            }

            return new RaidWorldEntitySyncMsg
            {
                entities = _snapshotScratch.ToArray()
            };
        }

        private static int _lastWorldEntityCount = -1;

        public static void BroadcastWorldEntitySync()
        {
            if (!CanHostBroadcast) return;
            RaidWorldEntitySyncMsg msg = BuildWorldEntitySyncMsg();
            int count = msg.entities != null ? msg.entities.Length : 0;
            // Skip consecutive empty snapshots when no boss pillars/hazards exist on the arena
            if (count == 0 && _lastWorldEntityCount == 0) return;
            _lastWorldEntityCount = count;
            NetworkServer.SendToAll(msg, count == 0 ? Channels.Reliable : Channels.Unreliable);
        }

        public static void ApplyWorldEntitySync(RaidWorldEntitySyncMsg msg)
        {
            _seenIdsScratch.Clear();

            if (msg.entities != null)
            {
                for (int i = 0; i < msg.entities.Length; i++)
                {
                    RaidWorldEntityNet e = msg.entities[i];
                    _seenIdsScratch.Add(e.entityId);

                    if (!_clientProxies.TryGetValue(e.entityId, out ClientEntityProxy proxy) || proxy == null || proxy.root == null || proxy.kind != e.kind)
                    {
                        if (proxy != null && proxy.root != null)
                        {
                            SafeDestroy(proxy.root);
                        }
                        proxy = CreateClientProxy(e);
                        _clientProxies[e.entityId] = proxy;
                    }

                    UpdateClientProxy(proxy, e);
                }
            }

            // Destroy proxies no longer present on Host
            _staleIdsScratch.Clear();
            foreach (var kv in _clientProxies)
            {
                if (!_seenIdsScratch.Contains(kv.Key))
                {
                    _staleIdsScratch.Add(kv.Key);
                }
            }
            for (int i = 0; i < _staleIdsScratch.Count; i++)
            {
                int id = _staleIdsScratch[i];
                if (_clientProxies.TryGetValue(id, out ClientEntityProxy stale) && stale != null && stale.root != null)
                {
                    SafeDestroy(stale.root);
                }
                _clientProxies.Remove(id);
            }
        }

        public static void ClearAllClientProxies()
        {
            foreach (var kv in _clientProxies)
            {
                if (kv.Value != null && kv.Value.root != null)
                {
                    SafeDestroy(kv.Value.root);
                }
            }
            _clientProxies.Clear();
            _seenIdsScratch.Clear();
            _staleIdsScratch.Clear();
        }

        private static ClientEntityProxy CreateClientProxy(RaidWorldEntityNet e)
        {
            GameObject root = new GameObject($"RaidClientProxy_{e.kind}_{e.entityId}");
            root.transform.position = new Vector3(e.position.x, e.position.y, 0f);
            root.transform.rotation = Quaternion.Euler(0f, 0f, e.rotZ);

            var proxy = new ClientEntityProxy { root = root, kind = e.kind };

            switch (e.kind)
            {
                case RaidWorldEntityKind.AstralPillar:
                    proxy.mainSr = AddWorldSprite(root.transform, "PillarBody", ProceduralSprites.GetRoundedRect(48, 96, 6), Vector3.zero, 0.85f, 2.25f, new Color(0.18f, 0.22f, 0.36f, 0.96f), 11);
                    AddWorldSprite(root.transform, "PillarRune", ProceduralSprites.GetSolidSquare(16), Vector3.zero, 0.22f, 1.65f, new Color(0.96f, 0.72f, 0.25f, 0.92f), 12);
                    proxy.hpFill = CreateProxyHpBar(root.transform, new Vector3(0f, 1.45f, 0f), 1.35f, new Color(0.96f, 0.72f, 0.25f));
                    break;

                case RaidWorldEntityKind.AstralTwin:
                    proxy.mainSr = AddWorldSprite(root.transform, "TwinBody", ProceduralSprites.GetCircle(128), Vector3.zero, 1.25f, 1.25f, new Color(0.06f, 0.08f, 0.18f, 0.92f), 10);
                    AddWorldSprite(root.transform, "TwinRing", ProceduralSprites.GetBaguaRing(128), Vector3.zero, 1.65f, 1.65f, new Color(0.62f, 0.88f, 1.00f, 0.85f), 11);
                    proxy.hpFill = CreateProxyHpBar(root.transform, new Vector3(0f, 1.25f, 0f), 1.60f, new Color(0.54f, 0.88f, 1.00f));
                    break;

                case RaidWorldEntityKind.ForgeLavaZone:
                    float lavaW = Mathf.Max(1.0f, e.radius * 2.0f);
                    proxy.mainSr = AddWorldSprite(root.transform, "LavaFill", ProceduralSprites.GetCircle(64), Vector3.zero, lavaW, 0.52f, new Color(1.00f, 0.34f, 0.08f, 0.72f), 5);
                    AddWorldSprite(root.transform, "LavaRim", ProceduralSprites.GetRing(128, 0.14f), Vector3.zero, lavaW * 1.04f, 0.60f, new Color(0.98f, 0.78f, 0.18f, 0.90f), 6);
                    break;

                case RaidWorldEntityKind.ChaosLaserWall:
                    proxy.mainSr = AddWorldSprite(root.transform, "LaserWall", ProceduralSprites.GetSolidSquare(32), Vector3.zero, 0.55f, 15.0f, new Color(0.00f, 0.90f, 1.00f, 0.78f), 18);
                    break;

                case RaidWorldEntityKind.ImperialSword:
                    proxy.mainSr = AddWorldSprite(root.transform, "ImperialSword", ProceduralSprites.GetSpearHead(96, 24), Vector3.zero, 1.65f, 0.32f, new Color(1.00f, 0.84f, 0.24f, 0.96f), 20);
                    break;

                case RaidWorldEntityKind.HealOrb:
                    proxy.mainSr = AddWorldSprite(root.transform, "OrbHalo", ProceduralSprites.GetGlowHalo(128), Vector3.zero, 1.85f, 1.85f, new Color(0.22f, 0.96f, 0.54f, 0.48f), 14);
                    AddWorldSprite(root.transform, "OrbRing", ProceduralSprites.GetRing(128, 0.16f), Vector3.zero, 0.92f, 0.92f, new Color(0.22f, 0.96f, 0.54f, 0.96f), 15);
                    AddWorldSprite(root.transform, "OrbCore", ProceduralSprites.GetCircle(64), Vector3.zero, 0.52f, 0.52f, new Color(0.95f, 1f, 0.72f, 1f), 16);
                    break;

                case RaidWorldEntityKind.WormholePortal:
                    Color pCol = (e.flags == 1) ? new Color(0.96f, 0.72f, 0.25f, 0.90f) : new Color(0.55f, 0.85f, 1.00f, 0.90f);
                    proxy.mainSr = AddWorldSprite(root.transform, "PortalRing", ProceduralSprites.GetBaguaRing(128), Vector3.zero, 1.9f, 2.5f, pCol, 12);
                    AddWorldSprite(root.transform, "PortalCore", ProceduralSprites.GetCircle(64), Vector3.zero, 1.0f, 1.5f, new Color(0.04f, 0.02f, 0.10f, 0.88f), 11);
                    break;

                case RaidWorldEntityKind.BloodmoonSword:
                    proxy.mainSr = AddWorldSprite(root.transform, "BloodSword", ProceduralSprites.GetSpearHead(96, 24), Vector3.zero, 1.18f, 0.18f, new Color(1f, 0.24f, 0.26f, 0.96f), 20);
                    break;

                case RaidWorldEntityKind.AstralAnomaly:
                    bool superG = e.flags == 1;
                    float diam = Mathf.Max(2f, e.radius * 2f);
                    Color aCol = superG ? new Color(0.96f, 0.34f, 0.18f, 0.28f) : new Color(0.55f, 0.88f, 1.00f, 0.28f);
                    proxy.mainSr = AddWorldSprite(root.transform, "AnomalyField", ProceduralSprites.GetCircle(128), Vector3.zero, diam, diam, aCol, 7);
                    AddWorldSprite(root.transform, "AnomalyRim", ProceduralSprites.GetRing(128, 0.06f), Vector3.zero, diam, diam, new Color(aCol.r, aCol.g, aCol.b, 0.85f), 8);
                    break;

                case RaidWorldEntityKind.EventHorizon:
                    proxy.mainSr = AddWorldSprite(root.transform, "HorizonCore", ProceduralSprites.GetCircle(64), Vector3.zero, 1.4f, 1.4f, new Color(0.02f, 0.02f, 0.04f, 0.96f), 21);
                    AddWorldSprite(root.transform, "HorizonRim", ProceduralSprites.GetRing(128, 0.16f), Vector3.zero, 1.95f, 1.95f, new Color(0.96f, 0.72f, 0.25f, 0.98f), 22);
                    break;

                case RaidWorldEntityKind.CombatProjectile:
                    Color projCol = UnpackRgbColor(e.hp);
                    float d = Mathf.Clamp(e.radius * 2.1f, 0.65f, 2.2f);
                    if (e.flags == 1)
                    {
                        // Piercing bolt / arrow / wave visual
                        proxy.mainSr = AddWorldSprite(root.transform, "ProjStreak", ProceduralSprites.GetEnergyStreak(128, 24), Vector3.zero, d * 1.85f, d * 0.58f, projCol, 20);
                        AddWorldSprite(root.transform, "ProjCore", ProceduralSprites.GetDiamondStar(64), Vector3.zero, d * 0.72f, d * 0.72f, Color.white, 21);
                    }
                    else
                    {
                        // Energy orb / fireball / blast visual
                        proxy.mainSr = AddWorldSprite(root.transform, "ProjHalo", ProceduralSprites.GetGlowHalo(64), Vector3.zero, d * 1.75f, d * 1.75f, new Color(projCol.r, projCol.g, projCol.b, 0.65f), 19);
                        AddWorldSprite(root.transform, "ProjCore", ProceduralSprites.GetCircle(64), Vector3.zero, d * 0.85f, d * 0.85f, Color.Lerp(projCol, Color.white, 0.45f), 20);
                    }
                    break;
            }

            return proxy;
        }

        private static Color UnpackRgbColor(int packedRgb)
        {
            float r = ((packedRgb >> 16) & 0xFF) / 255f;
            float g = ((packedRgb >> 8) & 0xFF) / 255f;
            float b = (packedRgb & 0xFF) / 255f;
            return new Color(r, g, b, 1f);
        }

        private static void UpdateClientProxy(ClientEntityProxy proxy, RaidWorldEntityNet e)
        {
            if (proxy == null || proxy.root == null) return;
            proxy.root.transform.position = new Vector3(e.position.x, e.position.y, 0f);
            proxy.root.transform.rotation = Quaternion.Euler(0f, 0f, e.rotZ);

            if (proxy.hpFill != null && e.maxHp > 0)
            {
                float ratio = Mathf.Clamp01((float)e.hp / e.maxHp);
                float fullW = (e.kind == RaidWorldEntityKind.AstralTwin) ? 1.52f : 1.28f;
                var sr = proxy.hpFill.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    ProceduralSprites.SetWorldSize(proxy.hpFill, sr.sprite, Mathf.Max(0.02f, fullW * ratio), 0.12f);
                }
            }

            if (e.kind == RaidWorldEntityKind.AstralTwin && proxy.mainSr != null)
            {
                bool incap = e.flags == 1;
                proxy.mainSr.color = incap ? new Color(0.18f, 0.20f, 0.28f, 0.55f) : new Color(0.06f, 0.08f, 0.18f, 0.92f);
            }
        }

        private static SpriteRenderer AddWorldSprite(Transform parent, string name, Sprite spr, Vector3 localPos, float w, float h, Color col, int order)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = spr;
            sr.color = col;
            sr.sortingOrder = order;
            ProceduralSprites.SetWorldSize(go.transform, spr, w, h);
            return sr;
        }

        private static Transform CreateProxyHpBar(Transform parent, Vector3 localPos, float width, Color fillCol)
        {
            AddWorldSprite(parent, "HpBarBg", ProceduralSprites.GetSolidSquare(16), localPos, width, 0.18f, new Color(0.05f, 0.06f, 0.08f, 0.88f), 19);
            var fillSr = AddWorldSprite(parent, "HpBarFill", ProceduralSprites.GetSolidSquare(16), localPos, width - 0.08f, 0.12f, fillCol, 20);
            return fillSr.transform;
        }

        private static void SafeDestroy(GameObject obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }
    }
}
