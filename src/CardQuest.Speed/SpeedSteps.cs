using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace CardQuest.Speed
{
    // 倍率の決まりと計算。UnityとBepInExに依存させず、ゲームの外の単体テストでも動かせるようにしている。
    internal static class SpeedSteps
    {
        internal const float MinimumSpeed = 1f;
        internal const float MaximumSpeed = 8f;

        // SpeedStepsの設定を読む。範囲外や読めない値は捨て、重複を除いて小さい順に並べる。
        // 小数点は設定ファイルの書き方に合わせて、PCの地域設定によらず「.」で読む。
        internal static float[] Parse(string text) => Parts(text)
            .Select(part => TryRead(part, out float value) ? value : (float?)null)
            .Where(value => value.HasValue).Select(value => value.Value)
            .Distinct().OrderBy(value => value).ToArray();

        // Parseが捨てる値（読めない・範囲外）を、書かれたとおりに返す。起動時の警告に使う。
        // 空の項目（「1,2,」の最後など）は、倍率の書き間違いではないので含めない。
        internal static string[] Invalid(string text) => Parts(text)
            .Where(part => part.Length > 0 && !TryRead(part, out _)).ToArray();

        private static IEnumerable<string> Parts(string text) => (text ?? string.Empty).Split(',').Select(part => part.Trim());

        private static bool TryRead(string part, out float value) =>
            float.TryParse(part, NumberStyles.Float, CultureInfo.InvariantCulture, out value) && value >= MinimumSpeed && value <= MaximumSpeed;

        // 今の倍率より大きい最初の候補へ進み、それより大きい候補が無ければ最小に戻る。stepsはParseの結果（小さい順で空でない）。
        internal static float Next(IReadOnlyList<float> steps, float current)
        {
            float next = steps.FirstOrDefault(step => step > current);
            return next > 0f ? next : steps[0];
        }
    }
}
