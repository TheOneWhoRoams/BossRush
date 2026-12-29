using System.Collections;
using UnityEngine;

public class PlayerKnockbackStaggerHelper
{
    private const float MovementThreshold = 0.01f;

    private Vector3 _knockbackVelocity;
    private Renderer[] _visualRenderers;
    private MaterialPropertyBlock _staggerPropertyBlock;
    private int _baseColorPropertyId;
    private int _legacyColorPropertyId;

    public void Initialize(Transform visualModel)
    {
        _staggerPropertyBlock = new MaterialPropertyBlock();
        _baseColorPropertyId = Shader.PropertyToID("_BaseColor");
        _legacyColorPropertyId = Shader.PropertyToID("_Color");

        if (visualModel != null)
        {
            _visualRenderers = visualModel.GetComponentsInChildren<Renderer>(true);
        }
        else
        {
            _visualRenderers = new Renderer[0];
        }
    }

    public void ApplyKnockback(
        Vector3 horizontalDirection,
        float horizontalForce,
        float upwardForce,
        Transform ownerTransform,
        ref float verticalVelocity)
    {
        Vector3 flatDirection = horizontalDirection;
        flatDirection.y = 0f;

        if (flatDirection.sqrMagnitude < MovementThreshold)
        {
            flatDirection = -ownerTransform.forward;
            flatDirection.y = 0f;
        }

        if (flatDirection.sqrMagnitude >= MovementThreshold)
        {
            flatDirection.Normalize();
        }

        if (horizontalForce < 0f)
        {
            horizontalForce = 0f;
        }

        _knockbackVelocity = flatDirection * horizontalForce;

        if (upwardForce > 0f)
        {
            verticalVelocity = upwardForce;
        }
    }

    public void ResetKnockback()
    {
        _knockbackVelocity = Vector3.zero;
    }

    public void StepStaggerMovement(
        float dt,
        float verticalVelocity,
        float groundDrag,
        float airDrag,
        CharacterController controller)
    {
        Vector3 finalVelocity = _knockbackVelocity;
        finalVelocity.y = verticalVelocity;

        controller.Move(finalVelocity * dt);

        float drag;
        bool isOnGround = controller.isGrounded == true && verticalVelocity <= 0f;
        if (isOnGround == true)
        {
            drag = groundDrag;
        }
        else
        {
            drag = airDrag;
        }

        _knockbackVelocity = Vector3.MoveTowards(_knockbackVelocity, Vector3.zero, drag * dt);
    }

    public void ApplyStaggerVisual(Color staggerTintColor)
    {
        if (_visualRenderers == null || _staggerPropertyBlock == null)
        {
            return;
        }

        _staggerPropertyBlock.Clear();
        _staggerPropertyBlock.SetColor(_baseColorPropertyId, staggerTintColor);
        _staggerPropertyBlock.SetColor(_legacyColorPropertyId, staggerTintColor);

        for (int i = 0; i < _visualRenderers.Length; i++)
        {
            Renderer currentRenderer = _visualRenderers[i];
            if (currentRenderer != null)
            {
                currentRenderer.SetPropertyBlock(_staggerPropertyBlock);
            }
        }
    }

    public void ClearStaggerVisual()
    {
        if (_visualRenderers == null)
        {
            return;
        }

        for (int i = 0; i < _visualRenderers.Length; i++)
        {
            Renderer currentRenderer = _visualRenderers[i];
            if (currentRenderer != null)
            {
                currentRenderer.SetPropertyBlock(null);
            }
        }
    }

    public IEnumerator RunStaggerRoutine(
        float staggerDuration,
        Resources resources,
        PlayerStateMachine stateMachine,
        CharacterController controller)
    {
        float duration = staggerDuration;
        if (duration < 0f)
        {
            duration = 0f;
        }

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed = elapsed + Time.deltaTime;
            yield return null;
        }

        ClearStaggerVisual();
        _knockbackVelocity = Vector3.zero;
        resources.RestorePoise();
        stateMachine.EndStagger(controller.isGrounded);
    }
}
