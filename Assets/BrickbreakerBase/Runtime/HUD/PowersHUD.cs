using System.Text;
using TMPro;
using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>List of the powers owned this run with their levels and current numbers. Display only.</summary>
    public class PowersHUD : MonoBehaviour
    {
        public TMP_Text ListText;

        private PowerState _powers;
        private readonly StringBuilder _text = new StringBuilder();

        private void Start()
        {
            GameManager gm = GameManager.Instance;
            if (gm == null || gm.Powers == null) return;

            _powers = gm.Powers;
            _powers.OnChanged.AddListener(Refresh);
            Refresh();
        }

        private void OnDestroy()
        {
            if (_powers != null) _powers.OnChanged.RemoveListener(Refresh);
        }

        private void Refresh()
        {
            PowerState p = _powers;
            _text.Clear();

            Family(PowerFamily.Vampirism, "Vampirism", "heal " + p.VampirismHeal);
            Family(PowerFamily.PhantomReflection, "Reflection", "balls " + p.ReflectionBalls);
            Family(PowerFamily.PhantomAftershock, "Aftershock", "balls " + p.AftershockBalls);
            Family(PowerFamily.Lightning, "Chain Lightning",
                p.ChainHitsRequired + " hits, " + p.ChainStrikes + "x " + p.ChainDamage);
            Family(PowerFamily.Explosion, "Explosion",
                p.ExplosionChance.ToString("0") + "%, dmg " + p.ExplosionDamage + ", range " + p.ExplosionRange);
            Family(PowerFamily.Piercing, "Lancer", "balls " + p.LancerBalls + ", pierce " + p.LancerPierce);
            Family(PowerFamily.Execution, "Executor", "balls " + p.ExecutorBalls + ", +" + p.ExecutorBonus);

            if (p.XpGainPercent > 0f) _text.Append("XP +").Append(p.XpGainPercent.ToString("0.#")).Append("%\n");
            if (p.Luck > 0f) _text.Append("Luck ").Append(p.Luck.ToString("0.#")).Append('\n');

            ListText.text = _text.ToString();
        }

        private void Family(PowerFamily family, string name, string detail)
        {
            int level = _powers.GetFamilyLevel(family);
            if (level == 0) return;

            _text.Append(name).Append("  Lv ").Append(level).Append("\n<size=75%><color=#AAB4C8>")
                .Append(detail).Append("</color></size>\n");
        }
    }
}
