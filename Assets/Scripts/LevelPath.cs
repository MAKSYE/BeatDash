using System.Collections.Generic;
using UnityEngine;

// Шлях гравця крізь рівень: старт -> орб розвороту №1 -> орб №2 -> ... -> фініш.
// Напрямок руху чергується: перша ділянка вправо, друга вліво, третя вправо...
// Користуються: LevelProgress (прогрес-бар), LevelMusicGuide (лінійка музики), тестовий старт.
// Це звичайний клас (не компонент), на об'єкти його вішати не треба.
public class LevelPath
{
    private readonly List<float> xs = new List<float>();   // X-координати вузлів: старт, орби, фініш
    private readonly bool hasFinish;

    // Зміни швидкості вздовж шляху: з відстані sd[i] діє множник sm[i] (перший запис діє від старту)
    private readonly List<float> sd = new List<float> { 0f };
    private readonly List<float> sm = new List<float> { 1f };

    // Повна довжина шляху до фінішу (0, якщо фініш не заданий)
    public float Total { get; private set; }

    // Напрямок руху на ділянці після стількох розворотів: 0 -> вправо (+1), 1 -> вліво (-1), 2 -> вправо...
    public static int DirFor(int reverseCount)
    {
        return (reverseCount % 2 == 0) ? 1 : -1;
    }

    // finishX = float.NaN, якщо фініш не потрібен (лінійка музики, тестовий старт).
    // warn = true: писати в Console, якщо орби пронумеровано неправильно.
    public LevelPath(float startX, float finishX, ReverseOrb[] orbs, bool warn = false)
    {
        xs.Add(startX);

        if (orbs != null && orbs.Length > 0)
        {
            System.Array.Sort(orbs, (a, b) => a.order.CompareTo(b.order));

            for (int i = 0; i < orbs.Length; i++)
            {
                if (warn && orbs[i].order != i + 1)
                {
                    Debug.LogWarning("[LevelPath] Орби розвороту мають бути пронумеровані 1, 2, 3... без пропусків і повторів. "
                        + "Орб '" + orbs[i].name + "' має Order=" + orbs[i].order + ", а очікується " + (i + 1) + ".");
                }
                xs.Add(orbs[i].transform.position.x);
            }
        }

        hasFinish = !float.IsNaN(finishX);
        if (hasFinish) xs.Add(finishX);

        for (int i = 0; i + 1 < xs.Count; i++)
        {
            float delta = xs[i + 1] - xs[i];
            Total += Mathf.Abs(delta);

            if (warn && delta * DirFor(i) < 0f)
            {
                Debug.LogWarning("[LevelPath] Ділянка №" + (i + 1) + " іде не в той бік: після " + i
                    + " розворотів гравець біжить " + (DirFor(i) > 0 ? "вправо" : "вліво")
                    + ", а наступний вузол (орб чи фініш) лежить в іншому боці.");
            }
        }
    }

    // Додає портали швидкості (SpeedPortal) до шляху: потрібно, щоб музика відповідала місцю на рівні.
    // Викликати після конструктора.
    public void SetSpeedPortals(SpeedPortal[] portals)
    {
        if (portals == null || portals.Length == 0) return;

        List<KeyValuePair<float, float>> list = new List<KeyValuePair<float, float>>();
        foreach (SpeedPortal p in portals)
            list.Add(new KeyValuePair<float, float>(Distance(p.afterReverseOrbs, p.transform.position.x), p.Multiplier));

        list.Sort((a, b) => a.Key.CompareTo(b.Key));

        foreach (KeyValuePair<float, float> kv in list)
        {
            if (kv.Key <= sd[sd.Count - 1] + 0.0001f)
            {
                sm[sm.Count - 1] = kv.Value;   // портал на початку чи в тій самій точці: просто міняє поточний множник
            }
            else
            {
                sd.Add(kv.Key);
                sm.Add(kv.Value);
            }
        }
    }

    // Множник швидкості на відстані d від старту
    public float MultiplierAt(float d)
    {
        float m = sm[0];
        for (int i = 0; i < sd.Count; i++)
        {
            if (sd[i] <= d + 0.0001f) m = sm[i];
        }
        return m;
    }

    // Скільки секунд гравець їде від старту до відстані d (базова швидкість baseSpeed × множники порталів)
    public float TimeAtDistance(float d, float baseSpeed)
    {
        baseSpeed = Mathf.Max(0.01f, baseSpeed);
        if (d <= 0f) return d / (baseSpeed * sm[0]);

        float t = 0f;
        for (int i = 0; i < sd.Count; i++)
        {
            float segStart = sd[i];
            bool last = i + 1 >= sd.Count;
            float segEnd = last ? float.PositiveInfinity : sd[i + 1];

            if (d <= segEnd) return t + (d - segStart) / (baseSpeed * sm[i]);
            t += (segEnd - segStart) / (baseSpeed * sm[i]);
        }
        return t;
    }

    // Яку відстань від старту гравець проїде за seconds секунд
    public float DistanceAtTime(float seconds, float baseSpeed)
    {
        baseSpeed = Mathf.Max(0.01f, baseSpeed);
        if (seconds <= 0f) return seconds * baseSpeed * sm[0];

        float rem = seconds;
        for (int i = 0; i < sd.Count; i++)
        {
            bool last = i + 1 >= sd.Count;
            float speed = baseSpeed * sm[i];
            float segTime = last ? float.PositiveInfinity : (sd[i + 1] - sd[i]) / speed;

            if (rem <= segTime) return sd[i] + rem * speed;
            rem -= segTime;
        }
        return sd[sd.Count - 1];
    }

    // Пройдений шлях від старту, коли гравець пройшов leg орбів і зараз стоїть у точці x
    public float Distance(int leg, float x)
    {
        leg = Mathf.Clamp(leg, 0, xs.Count - 1);

        float done = 0f;
        for (int i = 0; i < leg; i++) done += Mathf.Abs(xs[i + 1] - xs[i]);

        float inLeg;
        if (leg == 0) inLeg = x - xs[0];                 // лівіше за старт = від'ємна відстань
        else inLeg = Mathf.Abs(x - xs[leg]);

        // усередині ділянки не виходимо за її довжину
        if (leg + 1 < xs.Count)
        {
            float len = Mathf.Abs(xs[leg + 1] - xs[leg]);
            inLeg = Mathf.Min(inLeg, len);
        }

        return done + inLeg;
    }

    // Де на рівні (по X) гравець опиниться, пройшовши шлях довжиною d
    public float XAtDistance(float d, out int leg)
    {
        if (d <= 0f)
        {
            leg = 0;
            return xs[0] + d;
        }

        float rem = d;
        for (int i = 0; i + 1 < xs.Count; i++)
        {
            float len = Mathf.Abs(xs[i + 1] - xs[i]);
            if (rem <= len)
            {
                leg = i;
                return xs[i] + DirFor(i) * rem;
            }
            rem -= len;
        }

        // далі за останнім вузлом: продовжуємо в напрямку останньої ділянки
        leg = xs.Count - 1;
        return xs[leg] + DirFor(leg) * rem;
    }
}
