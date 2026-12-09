namespace CosmicRumble.Economy
{
    /// <summary>Names of the five playable characters. Proper names, so they are not translated.</summary>
    public static class CharacterNames
    {
        static readonly string[] Names = { "Nova", "Ember", "Tika", "Grav", "Vell" };

        public static string Get(int characterId) =>
            characterId >= 1 && characterId <= Names.Length ? Names[characterId - 1] : "?";
    }
}
