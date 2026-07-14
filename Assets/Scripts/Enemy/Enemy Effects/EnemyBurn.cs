using UnityEngine;
using static GameManager;

public class EnemyBurn : MonoBehaviour, IEnemyEffect
{
    [SerializeField] float damage = 1f;

    EnemyEffect effect = EnemyEffect.Burn;

    void IEnemyEffect.EffectBegin(EnemyController enemy)
    {
        EnemyStatusVisual.Apply(enemy, EnemyEffect.Burn, true);
    }

    void IEnemyEffect.EffectEnd(EnemyController enemy)
    {
        EnemyStatusVisual.Apply(enemy, EnemyEffect.Burn, false);
    }

    void IEnemyEffect.EffectTick(EnemyController enemy)
    {
        enemy.TakeDamage(damage, default, applyImpactFeel: false);
    }

    EnemyEffect IEnemyEffect.getEffect()
    {
        return effect;
    }

    private void Start()
    {
        Instance.enemyEffect[effect] = this;
    }
}
