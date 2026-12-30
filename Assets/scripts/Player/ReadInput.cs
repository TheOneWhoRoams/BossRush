using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class ReadInput : MonoBehaviour
{
    [SerializeField] private bool logInputs = false;
    [SerializeField] private float sprintHoldThreshold = 0.20f;

    private Vector2 _moveInput;
    private Vector2 _lookInput;
    private bool _isRollHeld;
    private bool _isSprintHeld;
    private float _rollHoldTimer;
    private bool _isHeavyAttackHeld;

    public Vector2 MoveInput
    {
        get { return _moveInput; }
    }

    public Vector2 LookInput
    {
        get { return _lookInput; }
    }

    public bool IsSprintHeld
    {
        get { return _isSprintHeld; }
    }

    public bool IsHeavyAttackHeld
    {
        get { return _isHeavyAttackHeld; }
    }

    public event Action OnJumpPressed;
    public event Action OnRollPressed;
    public event Action OnLightAttackPressed;
    public event Action OnHeavyAttackPressed;
    public event Action OnHeavyAttackReleased;
    public event Action OnShootPressed;
    public event Action OnShootReleased;
    public event Action OnDrinkPotionPressed;
    public event Action OnLockOnPressed;

    private void Update()
    {
        if (_isRollHeld == true && _isSprintHeld == false)
        {
            _rollHoldTimer = _rollHoldTimer + Time.deltaTime;
            if (_rollHoldTimer >= sprintHoldThreshold)
            {
                _isSprintHeld = true;
                LogInput("Sprint Hold");
            }
        }
    }

    private void OnDisable()
    {
        _isRollHeld = false;
        _isSprintHeld = false;
        _rollHoldTimer = 0f;
        _isHeavyAttackHeld = false;
    }

    private void OnGroundMove(InputValue value)
    {
        _moveInput = value.Get<Vector2>();
    }

    private void OnLook(InputValue value)
    {
        _lookInput = value.Get<Vector2>();
    }

    private void OnJump(InputValue value)
    {
        if (value.isPressed == false)
        {
            return;
        }

        LogInput("Jump");

        if (OnJumpPressed != null)
        {
            OnJumpPressed.Invoke();
        }
    }

    private void OnRoll(InputValue value)
    {
        if (value.isPressed == true)
        {
            _isRollHeld = true;
            _isSprintHeld = false;
            _rollHoldTimer = 0f;
            return;
        }

        bool shouldTriggerRoll = _isRollHeld == true && _isSprintHeld == false;
        _isRollHeld = false;
        _isSprintHeld = false;
        _rollHoldTimer = 0f;

        if (shouldTriggerRoll == true)
        {
            LogInput("Roll");

            if (OnRollPressed != null)
            {
                OnRollPressed.Invoke();
            }
        }
    }

    private void OnLAttack(InputValue value)
    {
        if (value.isPressed == false)
        {
            return;
        }

        LogInput("Light Attack");

        if (OnLightAttackPressed != null)
        {
            OnLightAttackPressed.Invoke();
        }
    }

    private void OnHAttack(InputValue value)
    {
        if (value.isPressed == true)
        {
            _isHeavyAttackHeld = true;
            LogInput("Heavy Attack Pressed");

            if (OnHeavyAttackPressed != null)
            {
                OnHeavyAttackPressed.Invoke();
            }
        }
        else
        {
            _isHeavyAttackHeld = false;
            LogInput("Heavy Attack Released");

            if (OnHeavyAttackReleased != null)
            {
                OnHeavyAttackReleased.Invoke();
            }
        }
    }

    private void OnShoot(InputValue value)
    {
        if (value.isPressed == true)
        {
            LogInput("Shoot Pressed");

            if (OnShootPressed != null)
            {
                OnShootPressed.Invoke();
            }
        }
        else
        {
            LogInput("Shoot Released");

            if (OnShootReleased != null)
            {
                OnShootReleased.Invoke();
            }
        }
    }

    private void OnDrinkPotion(InputValue value)
    {
        if (value.isPressed == false)
        {
            return;
        }

        LogInput("Drink Potion");

        if (OnDrinkPotionPressed != null)
        {
            OnDrinkPotionPressed.Invoke();
        }
    }

    private void OnLockOn(InputValue value)
    {
        if (value.isPressed == false)
        {
            return;
        }

        LogInput("Lock On");

        if (OnLockOnPressed != null)
        {
            OnLockOnPressed.Invoke();
        }
    }

    private void LogInput(string actionName)
    {
        if (logInputs == true)
        {
            Debug.Log(actionName);
        }
    }
}