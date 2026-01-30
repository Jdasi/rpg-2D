
namespace RPG.Combat.AI.Modules;

internal class AIModule_Magi : AIModule
{
    protected override float AdvanceFactor => 0.5f;
    protected override float RegroupFactor => 2f;
    protected override float SnipeFactor => 1f;
}
