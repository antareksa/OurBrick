using UnityEngine;

namespace PaddleGame
{
    /// <summary>A small rule change that comes with a character.</summary>
    public enum CharacterTrait { None, Vitality, Fortune, Plague }

    /// <summary>
    /// A starter deck, like a Vampire Survivors character: the balls and skills a run begins with,
    /// plus one trait. Picked on the main menu before the run starts.
    /// </summary>
    public class CharacterDef
    {
        public string Name;
        public string Tagline;
        public BallType[] Balls;
        public SkillType[] Skills = new SkillType[0];
        public CharacterTrait Trait;
        public string TraitText;
        public Color Color;
    }

    public static class Characters
    {
        public static readonly CharacterDef[] All =
        {
            new CharacterDef
            {
                Name = "Classic", Tagline = "No tricks. Learn the field.",
                Balls = new[] { BallType.Normal, BallType.Normal, BallType.Normal },
                Trait = CharacterTrait.None, TraitText = "No trait",
                Color = new Color32(240, 240, 240, 255),
            },
            new CharacterDef
            {
                Name = "Pyro", Tagline = "Everything burns.",
                Balls = new[] { BallType.Normal, BallType.Bomb, BallType.Fire },
                Trait = CharacterTrait.None, TraitText = "Napalm combo is on from the start",
                Color = new Color32(255, 140, 38, 255),
            },
            new CharacterDef
            {
                Name = "Medic", Tagline = "Hard to kill.",
                Balls = new[] { BallType.Normal, BallType.Normal, BallType.Vampire },
                Trait = CharacterTrait.Vitality, TraitText = "+20 max HP, 20% fewer drops",
                Color = new Color32(190, 20, 80, 255),
            },
            new CharacterDef
            {
                Name = "Gambler", Tagline = "Luck is a build.",
                Balls = new[] { BallType.Gambler, BallType.Gambler, BallType.Normal },
                Trait = CharacterTrait.Fortune, TraitText = "Coins are worth 50% more",
                Color = new Color32(255, 217, 77, 255),
            },
            new CharacterDef
            {
                Name = "Swarm", Tagline = "Too many to count.",
                Balls = new[] { BallType.Satellite, BallType.Split, BallType.Normal },
                Skills = new[] { SkillType.Multiball },
                Trait = CharacterTrait.None, TraitText = "Starts with the Multiball skill",
                Color = new Color32(77, 240, 217, 255),
            },
            new CharacterDef
            {
                Name = "Plague", Tagline = "Let it spread.",
                Balls = new[] { BallType.Virus, BallType.Fire, BallType.Normal },
                Trait = CharacterTrait.Plague, TraitText = "Burning bricks are also infected",
                Color = new Color32(179, 255, 38, 255),
            },
        };

        public static string DeckText(CharacterDef character)
        {
            System.Text.StringBuilder text = new System.Text.StringBuilder();
            foreach (BallType ball in character.Balls) Append(text, Loadout.BallNames[(int)ball]);
            foreach (SkillType skill in character.Skills) Append(text, Loadout.SkillNames[(int)skill] + " (skill)");
            return text.ToString();
        }

        private static void Append(System.Text.StringBuilder text, string name)
        {
            if (text.Length > 0) text.Append(", ");
            text.Append(name);
        }
    }

    /// <summary>What is kept between runs: the chosen character and the unlocked gallery images.</summary>
    public static class PaddleSave
    {
        private const string CharacterKey = "paddle.character";
        private const string GalleryKey = "paddle.gallery";

        public static int Character
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(CharacterKey, 0), 0, Characters.All.Length - 1);
            set { PlayerPrefs.SetInt(CharacterKey, value); PlayerPrefs.Save(); }
        }

        public static bool IsUnlocked(string id) => ("," + PlayerPrefs.GetString(GalleryKey, "") + ",").Contains("," + id + ",");

        /// <summary>Returns true when the image was not unlocked before.</summary>
        public static bool Unlock(string id)
        {
            if (IsUnlocked(id)) return false;
            string list = PlayerPrefs.GetString(GalleryKey, "");
            PlayerPrefs.SetString(GalleryKey, list.Length == 0 ? id : list + "," + id);
            PlayerPrefs.Save();
            return true;
        }
    }
}
