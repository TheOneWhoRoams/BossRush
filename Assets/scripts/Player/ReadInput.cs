using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class ReadInput : MonoBehaviour
{
    [SerializeField] private bool logInputs = false;

    private Vector2 _moveInput;
    private Vector2 _lookInput;

    public Vector2 MoveInput
    {
        get { return _moveInput; }
    }

    public Vector2 LookInput
    {
        get { return _lookInput; }
    }

    public event Action OnJumpPressed;
    public event Action OnRollPressed;
    public event Action OnLightAttackPressed;
    public event Action OnHeavyAttackPressed;
    public event Action OnShootPressed;
    public event Action OnShootReleased;
    public event Action OnDrinkPotionPressed;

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
        if (value.isPressed == false)
        {
            return;
        }

        LogInput("Roll");

        if (OnRollPressed != null)
        {
            OnRollPressed.Invoke();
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
        if (value.isPressed == false)
        {
            return;
        }

        LogInput("Heavy Attack");

        if (OnHeavyAttackPressed != null)
        {
            OnHeavyAttackPressed.Invoke();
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

    private void LogInput(string actionName)
    {
        if (logInputs == true)
        {
            Debug.Log(actionName);
        }
    }
}