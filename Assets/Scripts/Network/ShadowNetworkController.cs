using System.Collections;
using UnityEngine;
using Mirror;
using ShadowFight2D.Core;
using ShadowFight2D.Fighters;
using ShadowFight2D.UI;

namespace ShadowFight2D.Network
{
    public class ShadowNetworkController : MonoBehaviour
    {
        public static ShadowNetworkController Instance { get; private set; }

        public float syncInterval = 0.033f; // ~30Hz state sync
        public float inputSendInterval = 0.033f; // ~30Hz continuous input throttle (discrete actions send immediately)
        public float raidBossStateInterval = 0.066f; // ~15Hz Boss Raid state sync
        public float raidEntitySyncInterval = 0.05f; // ~20Hz Persistent World Entity & Flying Projectile visual proxies
        private float _lastSyncTime = 0f;
        private float _lastInputSendTime = 0f;
        private float _lastSentH = 0f;
        private float _lastSentV = 0f;
        private bool _lastSentBlock = false;
        private float _lastRaidBossStateTime = 0f;
        private float _lastRaidEntitySyncTime = 0f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        private void Update()
        {
            if (ShadowNetworkManager.Instance == null || !ShadowNetworkManager.Instance.IsNetworkActive)
                return;

            if (GameManager.Instance == null)
                return;

            // Dedicated Co-op Boss Raid network sync loop (completely isolated from PvP 1v1)
            if (ShadowNetworkManager.Instance.isBossRaidNetworkSession)
            {
                UpdateBossRaidNetworkSync();
                return;
            }

            // 1. If Client (Player 2): Send Inputs to Host every frame
            if (NetworkClient.isConnected && !NetworkServer.active)
            {
                SendClientInputsToHost();
            }

            // 2. Periodic State Sync (Server-Authoritative, active combat/intro only to avoid menu spam)
            if (Time.time - _lastSyncTime >= syncInterval)
            {
                _lastSyncTime = Time.time;

                bool inMatch = FightHUD.Instance == null
                    || FightHUD.Instance.matchState == MatchState.Fighting
                    || FightHUD.Instance.matchState == MatchState.RoundIntro;
                if (NetworkServer.active && inMatch)
                {
                    SendFighterSync(GameManager.Instance.player1, 1);

                    if (GameManager.Instance.player2 != null)
                    {
                        SendFighterSync(GameManager.Instance.player2, 2);
                    }
                }
            }

            // 3. Sync flying projectiles & persistent hazards (e.g. DarkSurge, Arrows, Wormhole, Lava) to Online PvP Clients (~20Hz Unreliable)
            if (NetworkServer.active && Time.time - _lastRaidEntitySyncTime >= raidEntitySyncInterval)
            {
                bool inMatch = FightHUD.Instance == null
                    || FightHUD.Instance.matchState == MatchState.Fighting
                    || FightHUD.Instance.matchState == MatchState.RoundIntro;
                if (inMatch)
                {
                    _lastRaidEntitySyncTime = Time.time;
                    BossRaidNetworkBridge.BroadcastWorldEntitySync();
                }
            }
        }

        private void SendClientInputsToHost()
        {
            if (FightHUD.Instance != null && FightHUD.Instance.matchState != MatchState.Fighting)
                return;

            int myPlayerId = ShadowNetworkManager.Instance != null ? ShadowNetworkManager.Instance.assignedLocalPlayerId : 2;
            if (myPlayerId <= 0) return; // Spectator doesn't send fighter inputs

            float horizontal = 0f;
            float vertical = 0f;

            // Client supports either WASD or Arrows for comfort
            if (InputHelper.IsKey(KeyCode.A) || InputHelper.IsKey(KeyCode.LeftArrow)) horizontal -= 1f;
            if (InputHelper.IsKey(KeyCode.D) || InputHelper.IsKey(KeyCode.RightArrow)) horizontal += 1f;
            if (InputHelper.IsKey(KeyCode.W) || InputHelper.IsKey(KeyCode.UpArrow)) vertical += 1f;
            if (InputHelper.IsKey(KeyCode.S) || InputHelper.IsKey(KeyCode.DownArrow)) vertical -= 1f;

            bool jump = InputHelper.IsKeyDown(KeyCode.W) || InputHelper.IsKeyDown(KeyCode.Space) || InputHelper.IsKeyDown(KeyCode.UpArrow);
            bool dash = InputHelper.IsKeyDown(KeyCode.LeftShift) || InputHelper.IsKeyDown(KeyCode.RightShift);
            bool attack = InputHelper.IsKeyDown(KeyCode.J) || InputHelper.IsKeyDown(KeyCode.Keypad1) || InputHelper.IsKeyDown(KeyCode.B);
            bool heavy = InputHelper.IsKeyDown(KeyCode.K) || InputHelper.IsKeyDown(KeyCode.Keypad2) || InputHelper.IsKeyDown(KeyCode.N);
            bool skill1 = InputHelper.IsKeyDown(KeyCode.U) || InputHelper.IsKeyDown(KeyCode.Keypad4) || InputHelper.IsKeyDown(KeyCode.H);
            bool skill2 = InputHelper.IsKeyDown(KeyCode.I) || InputHelper.IsKeyDown(KeyCode.Keypad5) || InputHelper.IsKeyDown(KeyCode.Y);
            bool block = InputHelper.IsKey(KeyCode.L) || InputHelper.IsKey(KeyCode.Keypad3) || InputHelper.IsKey(KeyCode.M);

            // Execute movement/jump/block locally for instant zero-input-lag feel;
            // discrete attacks/skills/dash run authoritatively on Host & broadcast exact VFX/SFX/Projectiles back to Client (prevents duplicate local VFX)
            FighterController localFighter = myPlayerId == 1 ? GameManager.Instance.player1 : GameManager.Instance.player2;
            if (localFighter != null && localFighter.controlType == ControlType.Human)
            {
                localFighter.ExecuteNetworkInputs(horizontal, vertical, jump, false, false, false, false, false, block);
            }

            // Smart Input Throttling: discrete actions or axis/block changes send immediately via Reliable;
            // continuous held movement / idle heartbeats throttle to ~30Hz via Unreliable (eliminates 144Hz+ spam)
            bool hasDiscreteAction = jump || dash || attack || heavy || skill1 || skill2;
            bool axisChanged = !Mathf.Approximately(horizontal, _lastSentH)
                || !Mathf.Approximately(vertical, _lastSentV)
                || block != _lastSentBlock;
            bool heartbeatDue = (Time.time - _lastInputSendTime) >= inputSendInterval;
            if (!hasDiscreteAction && !axisChanged && !heartbeatDue)
                return;

            _lastInputSendTime = Time.time;
            _lastSentH = horizontal;
            _lastSentV = vertical;
            _lastSentBlock = block;

            // Send packet to Server
            FighterInputMsg inputMsg = new FighterInputMsg
            {
                playerId = myPlayerId,
                horizontal = horizontal,
                vertical = vertical,
                jump = jump,
                dash = dash,
                attack = attack,
                heavy = heavy,
                skill1 = skill1,
                skill2 = skill2,
                block = block
            };

            NetworkClient.Send(inputMsg, (hasDiscreteAction || axisChanged) ? Channels.Reliable : Channels.Unreliable);
        }

        private void SendFighterSync(FighterController fighter, int playerId)
        {
            if (fighter == null) return;

            Rigidbody2D rb = fighter.GetComponent<Rigidbody2D>();
            Vector2 vel = rb != null ? rb.linearVelocity : Vector2.zero;

            FighterSyncMsg msg = new FighterSyncMsg
            {
                playerId = playerId,
                position = fighter.transform.position,
                velocity = vel,
                facing = fighter.facingDirection,
                health = fighter.currentHealth,
                mana = fighter.currentMana,
                stamina = fighter.currentStamina,
                state = (int)fighter.state,
                combo = fighter.ComboHits,
                weaponType = (int)fighter.weaponType,
                skill1 = (int)fighter.skill1,
                skill2 = (int)fighter.skill2,
                colorIndex = fighter.colorIndex,
                skinType = (int)fighter.skinType
            };

            if (NetworkServer.active)
            {
                NetworkServer.SendToAll(msg, Channels.Unreliable);
            }
        }

        private void UpdateBossRaidNetworkSync()
        {
            if (!Raid.BossRaidManager.IsRaidActiveGlobal) return;

            var net = ShadowNetworkManager.Instance;
            if (net == null) return;

            // 1. Client active fighter (Slots 0..2, never Spectator): send RaidInputMsg to Host
            if (NetworkClient.isConnected && !NetworkServer.active)
            {
                SendClientRaidInputsToHost(net);
                return;
            }

            // 2. Host authoritative broadcasts: ~30Hz Fighters (1-3P + Boss) & ~15Hz Boss/Arena State
            if (NetworkServer.active)
            {
                if (Time.time - _lastSyncTime >= syncInterval)
                {
                    _lastSyncTime = Time.time;
                    net.BroadcastRaidFighterSync();
                }

                if (Time.time - _lastRaidBossStateTime >= raidBossStateInterval)
                {
                    _lastRaidBossStateTime = Time.time;
                    net.BroadcastRaidBossState();
                }

                if (Time.time - _lastRaidEntitySyncTime >= raidEntitySyncInterval)
                {
                    _lastRaidEntitySyncTime = Time.time;
                    BossRaidNetworkBridge.BroadcastWorldEntitySync();
                }
            }
        }

        private void SendClientRaidInputsToHost(ShadowNetworkManager net)
        {
            if (FightHUD.Instance != null && FightHUD.Instance.matchState != MatchState.Fighting)
                return;

            int mySlot = net.raidLocalAssignedSlot;
            if (mySlot < 0 || mySlot >= ShadowNetworkManager.RAID_MAX_FIGHTER_SLOTS)
                return; // Spectators never send fighter inputs

            FighterController localFighter = Raid.BossRaidManager.Instance.GetLocalControlledPlayer();
            if (localFighter != null && (localFighter.IsDead || localFighter.isDowned))
                return;

            float horizontal = 0f;
            float vertical = 0f;
            if (InputHelper.IsKey(KeyCode.A) || InputHelper.IsKey(KeyCode.LeftArrow)) horizontal -= 1f;
            if (InputHelper.IsKey(KeyCode.D) || InputHelper.IsKey(KeyCode.RightArrow)) horizontal += 1f;
            if (InputHelper.IsKey(KeyCode.W) || InputHelper.IsKey(KeyCode.UpArrow)) vertical += 1f;
            if (InputHelper.IsKey(KeyCode.S) || InputHelper.IsKey(KeyCode.DownArrow)) vertical -= 1f;

            bool jump = InputHelper.IsKeyDown(KeyCode.W) || InputHelper.IsKeyDown(KeyCode.Space) || InputHelper.IsKeyDown(KeyCode.UpArrow);
            bool dash = InputHelper.IsKeyDown(KeyCode.LeftShift) || InputHelper.IsKeyDown(KeyCode.RightShift);
            bool attack = InputHelper.IsKeyDown(KeyCode.J) || InputHelper.IsKeyDown(KeyCode.Keypad1) || InputHelper.IsKeyDown(KeyCode.B);
            bool heavy = InputHelper.IsKeyDown(KeyCode.K) || InputHelper.IsKeyDown(KeyCode.Keypad2) || InputHelper.IsKeyDown(KeyCode.N);
            bool skill1 = InputHelper.IsKeyDown(KeyCode.U) || InputHelper.IsKeyDown(KeyCode.Keypad4) || InputHelper.IsKeyDown(KeyCode.H);
            bool skill2 = InputHelper.IsKeyDown(KeyCode.I) || InputHelper.IsKeyDown(KeyCode.Keypad5) || InputHelper.IsKeyDown(KeyCode.Y);
            bool block = InputHelper.IsKey(KeyCode.L) || InputHelper.IsKey(KeyCode.Keypad3) || InputHelper.IsKey(KeyCode.M);

            bool hasDiscreteAction = jump || dash || attack || heavy || skill1 || skill2;
            bool axisChanged = !Mathf.Approximately(horizontal, _lastSentH)
                || !Mathf.Approximately(vertical, _lastSentV)
                || block != _lastSentBlock;
            bool heartbeatDue = (Time.time - _lastInputSendTime) >= inputSendInterval;
            if (!hasDiscreteAction && !axisChanged && !heartbeatDue)
                return;

            _lastInputSendTime = Time.time;
            _lastSentH = horizontal;
            _lastSentV = vertical;
            _lastSentBlock = block;

            NetworkClient.Send(new RaidInputMsg
            {
                slotIndex = mySlot,
                horizontal = horizontal,
                vertical = vertical,
                jump = jump,
                dash = dash,
                attack = attack,
                heavy = heavy,
                skill1 = skill1,
                skill2 = skill2,
                block = block
            }, (hasDiscreteAction || axisChanged) ? Channels.Reliable : Channels.Unreliable);
        }

        public static void SendCombatAction(int sourcePlayerId, int actionType, Vector2 position, int damage = 0, Vector2 knockback = default, bool isHeavy = false)
        {
            if (ShadowNetworkManager.Instance == null || !ShadowNetworkManager.Instance.IsNetworkActive)
                return;

            CombatActionMsg msg = new CombatActionMsg
            {
                sourcePlayerId = sourcePlayerId,
                actionType = actionType,
                position = position,
                damage = damage,
                knockback = knockback,
                isHeavy = isHeavy
            };

            if (NetworkServer.active)
            {
                NetworkServer.SendToAll(msg, Channels.Unreliable);
            }
            else if (NetworkClient.isConnected)
            {
                NetworkClient.Send(msg);
            }
        }
    }
}
