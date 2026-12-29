using System;
using UnityEngine;

public enum PlayerState
{
    Idle,
    Moving,
    Sprinting,
    Rolling,
    Airborne,
    Staggered,
    Attacking,
    Shooting,
    Healing,
    Dead
}

public class PlayerStateMachine : MonoBehaviour
{
    private PlayerState _currentState = PlayerState.Idle;

    public PlayerState CurrentState
    {
        get { return _currentState; }
    }

    public event Action<PlayerState, PlayerState> OnStateChanged;

    public bool CanMoveXZ
    {
        get
        {
            switch (_currentState)
            {
                case PlayerState.Idle:
                case PlayerState.Moving:
                case PlayerState.Sprinting:
                    return true;

                default:
                    return false;
            }
        }
    }

    public bool CanJump
    {
        get { return CanMoveXZ; }
    }

    public bool CanRoll
    {
        get { return CanMoveXZ; }
    }

    public bool CanAttack
    {
        get
        {
            if (CanMoveXZ == true)
            {
                return true;
            }

            if (_currentState == PlayerState.Airborne)
            {
                return true;
            }

            return false;
        }
    }

    public bool IsShooting
    {
        get { return _currentState == PlayerState.Shooting; }
    }

    public bool IsHealing
    {
        get { return _currentState == PlayerState.Healing; }
    }

    public bool CanHeal
    {
        get { return CanMoveXZ; }
    }

    public bool IsStaggered
    {
        get { return _currentState == PlayerState.Staggered; }
    }

    public bool IsDead
    {
        get { return _currentState == PlayerState.Dead; }
    }

    public bool CanSprint(float currentStamina)
    {
        if (CanMoveXZ == false)
        {
            return false;
        }

        if (currentStamina <= 0f)
        {
            return false;
        }

        return true;
    }

    public void SetState(PlayerState newState)
    {
        if (_currentState == PlayerState.Dead)
        {
            return;
        }

        if (_currentState == PlayerState.Staggered && newState != PlayerState.Dead)
        {
            return;
        }

        if (_currentState == newState)
        {
            return;
        }

        PlayerState previousState = _currentState;
        _currentState = newState;

        if (OnStateChanged != null)
        {
            OnStateChanged.Invoke(previousState, newState);
        }
    }

    public void EndStagger(bool isGrounded)
    {
        if (_currentState != PlayerState.Staggered)
        {
            return;
        }

        PlayerState previousState = _currentState;
        PlayerState nextState;

        if (isGrounded == true)
        {
            nextState = PlayerState.Idle;
        }
        else
        {
            nextState = PlayerState.Airborne;
        }

        _currentState = nextState;

        if (OnStateChanged != null)
        {
            OnStateChanged.Invoke(previousState, nextState);
        }
    }

    public void Revive()
    {
        if (_currentState != PlayerState.Dead)
        {
            return;
        }

        PlayerState previousState = _currentState;
        _currentState = PlayerState.Idle;

        if (OnStateChanged != null)
        {
            OnStateChanged.Invoke(previousState, PlayerState.Idle);
        }
    }
}