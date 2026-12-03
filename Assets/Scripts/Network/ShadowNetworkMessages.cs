using Mirror;
using UnityEngine;
using ShadowFight2D.Core;

namespace ShadowFight2D.Network
{
    public struct FighterInputMsg : NetworkMessage
    {
        public int playerId;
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

    public struct FighterSyncMsg : NetworkMessage
    {
        public int playerId;
        public Vector2 position;
        public Vector2 velocity;
        public int facing;
        public int health;
        public float mana;
        public float stamina;
        public int state;
        public int combo;
        public int weaponType;
        public int skill1;
        public int skill2;
        public int colorIndex;
        public int skinType;
    }

    public struct CombatActionMsg : NetworkMessage
    {
        public int sourcePlayerId;
        public int actionType; // 0=NormalAttack, 1=HeavyAttack, 2=Skill1, 3=Skill2, 4=Parry, 5=Dash, 6=DamageDealt
        public Vector2 position;
        public int damage;
        public Vector2 knockback;
        public bool isHeavy;
    }

    public struct MatchStateMsg : NetworkMessage
    {
        public int matchState;
        public float matchTimer;
        public int p1Wins;
        public int p2Wins;
        public int currentRound;
        public int p1Weapon;
        public int p1Skill1;
        public int p1Skill2;
        public int p1ColorIndex;
        public int p1Skin;
        public int p2Weapon;
        public int p2Skill1;
        public int p2Skill2;
        public int p2ColorIndex;
        public int p2Skin;
        public int p1Arena;
        public int p2Arena;
        public int activeArena;
        public string mapVoteSummary;
        public string bannerText;
        public int p1Damage;
        public int p1MaxCombo;
        public int p1Parries;
        public int p2Damage;
        public int p2MaxCombo;
        public int p2Parries;
    }

    public struct PlayerAssignMsg : NetworkMessage
    {
        public int assignedPlayerId; // 1 = P1 (Cyan), 2 = P2 (Crimson), 0 = Spectator
        public bool isDedicatedServer;
    }

    public struct RequestJoinRoleMsg : NetworkMessage
    {
        public bool wantSpectator;
        public string playerName;
    }

    public struct NetworkPauseMsg : NetworkMessage
    {
        public bool isPaused;
        public bool isWaitingReplacement;
        public string reason;
    }

    public struct ReplacementOfferMsg : NetworkMessage
    {
        public int vacatedPlayerId; // 1 or 2
        public float timeLimitSeconds;
        public string leftPlayerName;
    }

    public struct ReplacementResponseMsg : NetworkMessage
    {
        public bool accepted;
    }

    public struct ReplacementOfferCancelledMsg : NetworkMessage
    {
        public string reason;
    }

    public struct RestartMatchMsg : NetworkMessage
    {
    }
}
