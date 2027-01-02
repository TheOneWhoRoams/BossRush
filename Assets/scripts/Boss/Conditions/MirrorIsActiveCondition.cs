public class MirrorIsActiveCondition : ICondition
{
    public bool Evaluate(BossContext context)
    {
        if (context == null)
        {
            return false;
        }

        if (context.WardenMirrors == null)
        {
            return false;
        }

        if (context.WardenMirrors.HasActiveCombatMirror == true)
        {
            return true;
        }

        return false;
    }
}
