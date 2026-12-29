using System;
using System.Collections;
using UnityEngine;

[RequireComponent(typeof(ReadInput))]
[RequireComponent(typeof(PlayerStateMachine))]
[RequireComponent(typeof(Resources))]
public class PlayerHealing : MonoBehaviour
{
    [Header("Visuals")]
    [SerializeField] private Transform flaskVisual;

    [Header("Healing Stats")]
    [SerializeField] private float healAmount = 40f;
    [SerializeField] private int maxFlasks = 5;
    [SerializeField] private float healDuration = 1.5f;
    [SerializeField] private float healDelay = 0.7f;

    public event Action OnHealStarted;
    public event Action OnHealInterrupted;
    public event Action<int, int> OnFlasksChanged;

    private ReadInput _input;
    private PlayerStateMachine _stateMachine;
    private Resources _resources;

    private int _currentFlasks;
    private bool _isHealingActive;

    public int CurrentFlasks
    {
        get { return _currentFlasks; }
    }

    public int MaxFlasks
    {
        get { return maxFlasks; }
    }

    private void Awake()
    {
        _input = GetComponent<ReadInput>();
        _stateMachine = GetComponent<PlayerStateMachine>();
        _resources = GetComponent<Resources>();

        _currentFlasks = maxFlasks;

        if (flaskVisual != null)
        {
            flaskVisual.gameObject.SetActive(false);
        }
    }

    private void OnEnable()
    {
        _input.OnDrinkPotionPressed += HandleFlaskPressed;
        _resources.OnDied += HandleDied;
        _stateMachine.OnStateChanged += HandleStateChanged;
    }

    private void OnDisable()
    {
        _input.OnDrinkPotionPressed -= HandleFlaskPressed;
        _resources.OnDied -= HandleDied;
        _stateMachine.OnStateChanged -= HandleStateChanged;
    }

    public void ResetFlasks()
    {
        StopAllCoroutines();
        _isHealingActive = false;
        _currentFlasks = maxFlasks;

        if (flaskVisual != null)
        {
            flaskVisual.gameObject.SetActive(false);
        }

        NotifyFlasksChanged();
    }

    private void HandleStateChanged(PlayerState previousState, PlayerState newState)
    {
        if (newState == PlayerState.Staggered)
        {
            InterruptHealing();
        }
    }

    private void HandleDied()
    {
        InterruptHealing();
    }

    private void InterruptHealing()
    {
        bool wasHealing = _isHealingActive;
        _isHealingActive = false;
        StopAllCoroutines();

        if (flaskVisual != null)
        {
            flaskVisual.gameObject.SetActive(false);
        }

        if (wasHealing == true && OnHealInterrupted != null)
        {
            OnHealInterrupted.Invoke();
        }
    }

    private bool CanStartHeal()
    {
        if (_stateMachine.CanHeal == false)
        {
            return false;
        }

        if (_resources.CurrentHealth <= 0f)
        {
            return false;
        }

        if (_currentFlasks <= 0)
        {
            return false;
        }

        return true;
    }

    private void HandleFlaskPressed()
    {
        if (CanStartHeal() == false)
        {
            return;
        }

        StartCoroutine(HealRoutine());
    }

    private IEnumerator HealRoutine()
    {
        _isHealingActive = true;
        _stateMachine.SetState(PlayerState.Healing);
        _resources.ResetStaminaRegenDelay();
        _currentFlasks = _currentFlasks - 1;
        NotifyFlasksChanged();

        if (OnHealStarted != null)
        {
            OnHealStarted.Invoke();
        }

        if (flaskVisual != null)
        {
            flaskVisual.gameObject.SetActive(true);
        }

        float delayElapsed = 0f;
        while (delayElapsed < healDelay)
        {
            delayElapsed = delayElapsed + Time.deltaTime;
            yield return null;
        }

        _resources.Heal(healAmount);

        float remainingTime = healDuration - healDelay;
        float remainingElapsed = 0f;
        while (remainingElapsed < remainingTime)
        {
            remainingElapsed = remainingElapsed + Time.deltaTime;
            yield return null;
        }

        if (flaskVisual != null)
        {
            flaskVisual.gameObject.SetActive(false);
        }

        _isHealingActive = false;
        _stateMachine.SetState(PlayerState.Idle);
    }

    private void NotifyFlasksChanged()
    {
        if (OnFlasksChanged != null)
        {
            OnFlasksChanged.Invoke(_currentFlasks, maxFlasks);
        }
    }
}