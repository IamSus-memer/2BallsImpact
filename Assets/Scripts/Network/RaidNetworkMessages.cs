using Mirror;
using UnityEngine;

namespace ShadowFight2D.Network
{
    public struct RaidJoinRoleMsg : NetworkMessage
    {
        public bool wantSpectator;
        public string playerName;
    }

    public struct RaidRoleSwitchRequestMsg : NetworkMessage
    {
        public bool wantSpectator;
        public int preferredSlot; // -1 = auto first empty slot, or 0..2
    }

    public struct RaidSlotConfigMsg : NetworkMessage
    {
        public int slotIndex; // 0..2
        public int skinType;
        public int colorIndex;
        public int weaponType;
        public int skill1;
        public int skill2;
        public bool isReady;
    }

    public struct RaidBossSelectMsg : NetworkMessage
    {
        public int bossId; // 0..5
    }

    public struct RaidSlotStateNet
    {
        public int slotIndex;
        public bool isOccupied;
        public int connectionId;
        public string playerName;
        public int skinType;
        public int colorIndex;
        public int weaponType;
        public int skill1;
        public int skill2;
        public bool isReady;
    }

    public struct RaidSpectatorInfoNet
    {
        public int connectionId;
        public string playerName;
    }

    public struct RaidLobbyStateMsg : NetworkMessage
    {
        public int selectedBossId;
        public int maxRoomMembers;
        public int totalRoomMembers;
        public bool isMatchInProgress;
        public RaidSlotStateNet[] slots;
        public RaidSpectatorInfoNet[] spectators;
        public string statusBanner;
    }

    public struct RaidRoleAssignMsg : NetworkMessage
    {
        public int assignedSlotIndex; // 0..2 = Fighter Slot, -1 = Spectator
        public bool isSpectator;
        public bool isHost;
    }

    public struct RaidRoomRejectedMsg : NetworkMessage
    {
        public string reason;
    }

    public struct RaidInputMsg : NetworkMessage
    {
        public int slotIndex; // 0..2
        public float horizontal;
        public float vertical;
        public bool jump;
        public bool dash;
        public bool attack;
        public bool heavy;
        public bool skill1;
        public bool skill2;
        public bool block;
    }

    public struct RaidMatchControlMsg : NetworkMessage
    {
        public int command; // 0=StartRaid, 1=ReturnToLobby, 2=RestartRaid, 3=MatchEnded, 4=MemberLeftMidMatch
        public int bossId;
        public bool partyWon;
        public string bannerText;
    }

    public struct RaidFighterSnapshotNet
    {
        public int entitySlot; // 0..2 = Raid Player Slot, 3 = Raid Boss
        public Vector2 position;
        public Vector2 velocity;
        public int facing;
        public int health;
        public int maxHealth;
        public float mana;
        public float stamina;
        public int state;
        public int combo;
        public float scale;
        public int weaponType;
        public int skill1;
        public int skill2;
        public int colorIndex;
        public int skinType;
        public bool isDowned;
        public float reviveProgress;
        public int totalDamageDealt;
        public int highestCombo;
        public int parryCount;
        public int revivesPerformed;
    }

    public struct RaidFighterSyncMsg : NetworkMessage
    {
        public RaidFighterSnapshotNet[] fighters;
    }

    public struct RaidBossStateMsg : NetworkMessage
    {
        public int bossId;
        public string bossDisplayName;
        public int bossPhase;
        public int barsRemaining;
        public int barsMax;
        public int virtualShieldHp;
        public int virtualShieldMaxHp;
        public float spaceShatterCrackPercent;
        public int remainingAstralPillars;
        public bool isOverheated;
        public bool isFlying;
        public bool isTransitioningPhase;
        public string mechanicStatusText;
        public int aggroSlotIndex; // 0..2, or -1
        public float matchTimeRemaining;
        public float elapsedRaidTime;
        public int sharedRevivesRemaining;
        public int sharedRevivesMax;
        public float chaosGravityOverride;
        public bool isChaosThroneMorphed;
        public bool isRaidFinished;
        public bool didPartyWin;
        public string resultReason;
    }

    public static class RaidVfxKind
    {
        public const byte TelegraphZone = 0;
        public const byte TelegraphCircle = 1;
        public const byte CyberScanBeam = 2;
        public const byte CyberLaserGridBlast = 3;
        public const byte ImperialJudgmentBeam = 4;
        public const byte ChaosRiftSlashLine = 5;
        public const byte ChaosVoidExplosion = 6;
        public const byte VoidEclipseHalo = 7;
        public const byte WindTornado = 8;
        public const byte WindLandingRing = 9;
        public const byte WindTempestFinisher = 10;
        public const byte BloodmoonSmokeSwirl = 11;
        public const byte ForgeLavaBurst = 12;
        public const byte RoyalDecreePulse = 13;
        public const byte BossAuraPulse = 14;
        public const byte SpaceCrackPulse = 15;
        public const byte BattleDebrisBurst = 16;
        public const byte FloorCrater = 17;
        public const byte DamageNumber = 18;
        public const byte StatusText = 19;
        public const byte Shockwave = 20;
        public const byte HealBurst = 21;
        public const byte MultiLayerBeam = 22;
        public const byte TriRealmWeaponSlash = 23;
        public const byte WindFlightTelegraph = 24;
        public const byte VerticalMagmaTelegraph = 25;
        public const byte ForgeMagmaGeyser = 26;
        // Core Combat VFX (synced to ALL Clients in Online Boss Raid & Online PvP 1v1)
        public const byte SlashArc = 27;
        public const byte CrossSlash = 28;
        public const byte ImpactFlash = 29;
        public const byte HitSparks = 30;
        public const byte EnergyPillar = 31;
        public const byte LightningStrike = 32;
        public const byte FireBurst = 33;
        public const byte SkillChargingSigil = 34;
        public const byte EnergyConvergence = 35;
        public const byte ShieldBarrier = 36;
        public const byte Afterimage = 37;
        public const byte GroundDebris = 38;
        public const byte DustCloud = 39;
        public const byte TeleportEffect = 40;
        // Remaining Elite/Boss Signature Particle VFX (100% Online Client parity)
        public const byte WindLeavesBurst = 41;
        public const byte BloodSiphonStream = 42;
        public const byte ArmorDeflectSparks = 43;
        public const byte DigitalShards = 44;
        public const byte CyberTitanMorphBurst = 45;
        public const byte CosmicStarBurst = 46;
    }

    public struct RaidVfxEventMsg : NetworkMessage
    {
        public byte vfxKind;
        public Vector2 posA;
        public Vector2 posB;
        public float param1;
        public float param2;
        public int intParam;
        public bool flag;
        public Color color;
        public string text;
    }

    public struct RaidSoundEventMsg : NetworkMessage
    {
        public int soundType;
        public float volume;
        public float pitch;
    }

    public static class RaidWorldEntityKind
    {
        public const byte AstralPillar = 1;
        public const byte AstralTwin = 2;
        public const byte ForgeLavaZone = 3;
        public const byte ChaosLaserWall = 4;
        public const byte ImperialSword = 5;
        public const byte HealOrb = 6;
        public const byte WormholePortal = 7;
        public const byte BloodmoonSword = 8;
        public const byte AstralAnomaly = 9;
        public const byte EventHorizon = 10;
        public const byte CombatProjectile = 11;
    }

    public struct RaidWorldEntityNet
    {
        public int entityId;
        public byte kind;
        public Vector2 position;
        public float rotZ;
        public float radius;
        public int hp;
        public int maxHp;
        public byte flags;
    }

    public struct RaidWorldEntitySyncMsg : NetworkMessage
    {
        public RaidWorldEntityNet[] entities;
    }
}
