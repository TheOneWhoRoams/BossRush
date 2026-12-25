using System.Collections;

public interface IBossCommand
{
    IEnumerator Execute(BossContext context);
    void Cleanup(BossContext context);
}
