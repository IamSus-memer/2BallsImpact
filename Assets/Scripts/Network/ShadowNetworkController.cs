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
        private float _lastSyncTime = 0f;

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

            // 1. If Client (Player 2): Send Inputs to Host every frame
            if (NetworkClient.isConnected && !NetworkServer.active)
            {
                SendClientInputsToHost();
            }

            // 2. Periodic State Sync
            if (Time.time - _lastSyncTime >= syncInterval)
            {
                _lastSyncTime = Time.time;

                if (NetworkServer.active)
                {
                    // Host sends Player 1 sync
                    SendFighterSync(GameManager.Instance.player1, 1);

                    // If Player 2 is simulated on server, send P2 sync as well
                    if (GameManager.Instance.player2 != null)
                    {
                        SendFighterSync(GameManager.Instance.player2, 2);
                    }
                }
                else if (NetworkClient.isConnected)
                {
                    int myId = ShadowNetworkManager.Instance != null ? ShadowNetworkManager.Instance.assignedLocalPlayerId : 2;
                    if (myId == 1 && GameManager.Instance.player1 != null && GameManager.Instance.player1.controlType == ControlType.Human)
                    {
                        SendFighterSync(GameManager.Instance.player1, 1);
                    }
                    else if (myId == 2 && GameManager.Instance.player2 != null && GameManager.Instance.player2.controlType == ControlType.Human)
                    {
                        SendFighterSync(GameManager.Instance.player2, 2);
                    }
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

            // Execute input locally for instant client responsiveness (zero-input-lag feel)
            FighterController localFighter = myPlayerId == 1 ? GameManager.Instance.player1 : GameManager.Instance.player2;
            if (localFighter != null && localFighter.controlType == ControlType.Human)
            {
                localFighter.ExecuteNetworkInputs(horizontal, vertical, jump, dash, attack, heavy, skill1, skill2, block);
            }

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

            NetworkClient.Send(inputMsg);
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
                state = (int)fighter.state,
                combo = fighter.ComboHits,
                weaponType = (int)fighter.weaponType,
                skill1 = (int)fighter.skill1,
                skill2 = (int)fighter.skill2
            };

            if (NetworkServer.active)
            {
                NetworkServer.SendToAll(msg);
            }
            else if (NetworkClient.isConnected)
            {
                NetworkClient.Send(msg);
            }
        }
    }
}
