using System;

public static class CultivationArtifactSelection
{
    public const int WheelCount = 7;
    public const int RelicCount = 30;
    public const int EquippedRelics = 4;

    public static int WheelFor(DiscipleState state, int index) => (state.wheelStyle + index) % WheelCount;

    public static int VisibleWheels(int realm)
    {
        return Math.Max(0, Math.Min(6, realm - 3));
    }

    public static float WheelDiameter(int index)
    {
        return 1.58f * (float)Math.Pow(1.2, Math.Max(0, index));
    }

    public static bool IsValid(DiscipleState state)
    {
        if (state.wheelStyle < 0 || state.wheelStyle >= WheelCount ||
            state.relicStyles == null || state.relicStyles.Length != EquippedRelics) return false;
        for (int i = 0; i < state.relicStyles.Length; i++)
        {
            int value = state.relicStyles[i];
            if (value < 0 || value >= RelicCount) return false;
            for (int previous = 0; previous < i; previous++)
                if (state.relicStyles[previous] == value) return false;
        }
        return true;
    }

    public static void Ensure(DiscipleState state, Random random = null)
    {
        state.displayName=CultivationDisplayNames.Safe(state.displayName);
        if (IsValid(state)) return;
        random = random ?? new Random(Guid.NewGuid().GetHashCode());
        state.wheelStyle = random.Next(WheelCount);
        // Existing valid loadouts are preserved. Only unassigned characters receive this common set.
        state.relicStyles = new[] {5,7,12,21};
    }
}

public static class CultivationDisplayNames
{
    public static string Safe(string text)
    {
        if(string.IsNullOrEmpty(text))return text;
        text=text.Normalize(System.Text.NormalizationForm.FormC);
        if (string.Equals(text, "Tuấn Béo", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(text, "Tuấn Beo", StringComparison.OrdinalIgnoreCase))
            return "Tuấn Béo";
        return System.Text.RegularExpressions.Regex.Replace(text,
            @"(?<![\p{L}])(?:béo|gầy|mập|ốm)(?![\p{L}])",m=>
            {
                string source=m.Value;
                string value=source.ToLowerInvariant() switch {"béo"=>"beo","gầy"=>"gãy","mập"=>"máp",_=>"ôm"};
                if(source==source.ToUpperInvariant())return value.ToUpperInvariant();
                if(char.IsUpper(source[0]))return char.ToUpperInvariant(value[0])+value.Substring(1);
                return value;
            },System.Text.RegularExpressions.RegexOptions.IgnoreCase|System.Text.RegularExpressions.RegexOptions.CultureInvariant);
    }
}
