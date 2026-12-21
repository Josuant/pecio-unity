// Pecio — lo que hay en el mar: el faro del islote y, debajo del agua, el arrecife, una ruina hundida y los bichos que
// dan vueltas. Todo con los modelos que ya hay; se ve por el cristal, a través del corte del agua.
using System.Collections.Generic;
using Pecio.Dioramas.Logic;
using UnityEngine;

namespace Pecio.Dioramas
{
    public sealed class SeaView : MonoBehaviour
    {
        struct Swimmer { public Transform T; public float R, Y, Speed, Phase, Squash; }

        readonly List<Swimmer> swimmers = new List<Swimmer>();

        static float Floor(float x, float z) => (float)Worlds.SeaBottom(x, z);

        public void Build(Material solid, GameObject[] models)
        {
            Transform Put(string name, float x, float z, float height, float yaw, float sink = 0.1f) =>
                CityView.Plant(models, name, transform, new Vector3(x, Floor(x, z) - sink, z), height, yaw);

            Put("Manglar", -2.7f, 2.5f, 2.5f, 0);
            Lighthouse(solid, -4.0f, 3.9f);

            Put("Columnata", 3.4f, -5.3f, 3.6f, 118, 0.5f);
            var fallen = Put("ColumnaGrande", 0.2f, -6.3f, 3.4f, 20, -0.35f);
            if (fallen != null) fallen.localRotation = Quaternion.Euler(0, 24, 84);
            Put("ColumnaGrande", 6.6f, 2.2f, 4.2f, 60, 0.4f);

            var rnd = new System.Random(5);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            string[] reef = { "CoralRojo", "CoralCerebro", "AbanicoMar", "Kelp", "CoralRojo", "Kelp" };
            for (int k = 0; k < 26; k++)
            {
                // pegados a los cristales, que es por donde se ven
                float u = R(-7.2f, 7.2f), v = -R(5.2f, 7.3f);
                bool front = k % 3 != 0;
                float x = front ? u : v, z = front ? v : u;
                var name = reef[k % reef.Length];
                Put(name, x, z, name == "Kelp" ? R(1.6f, 3.4f) : R(0.6f, 1.3f), R(0, 360));
            }

            string[] who = { "KoiKohaku", "KoiAsagi", "KoiKohaku", "Tortuga", "KoiAsagi", "KoiKohaku" };
            for (int k = 0; k < who.Length; k++)
            {
                bool turtle = who[k] == "Tortuga";
                var t = CityView.Plant(models, who[k], transform, Vector3.zero, turtle ? 0.5f : 0.42f, 0);
                if (t != null) swimmers.Add(new Swimmer { T = t, R = R(5.6f, 6.9f), Y = R(-3.4f, 0.4f), Speed = (turtle ? 0.09f : 0.16f) * (k % 2 == 0 ? 1 : -1), Phase = k * 1.05f });
            }
            Refresh(0);
        }

        void Lighthouse(Material solid, float x, float z)
        {
            var k = new MeshKit();
            Color white = MeshKit.Hex("#f4ecdc"), red = MeshKit.Hex("#c8503f"), stone = MeshKit.Hex("#a99a86"), iron = MeshKit.Hex("#39424a");
            float y = Floor(x, z) - 0.25f;
            k.Drum(x, y, z, 0.95f, 0.88f, 0.5f, stone); y += 0.5f;
            for (int i = 0; i < 5; i++)
            {
                float a = 0.66f - i * 0.055f;
                k.Drum(x, y, z, a, a - 0.055f, 0.72f, i % 2 == 0 ? white : red); y += 0.72f;
            }
            k.Drum(x, y, z, 0.62f, 0.62f, 0.12f, iron); y += 0.12f;
            k.Drum(x, y, z, 0.3f, 0.3f, 0.5f, MeshKit.Hex("#ffe9a8")); y += 0.5f;
            k.Drum(x, y, z, 0.46f, 0.04f, 0.42f, red);
            k.Block(x, Floor(x, z) + 0.2f, z - 0.68f, 0.34f, 0.7f, 0.12f, MeshKit.Hex("#6a4a33"));
            k.Make("Faro", transform, solid);
        }

        public void Refresh(float time)
        {
            foreach (var s in swimmers)
            {
                // un cuadrado redondeado, cerca de los cristales y lejos del monte del islote
                float a = s.Phase + time * s.Speed;
                Vector3 At(float q)
                {
                    float c = Mathf.Cos(q), n = Mathf.Sin(q), m = Mathf.Pow(Mathf.Pow(Mathf.Abs(c), 5) + Mathf.Pow(Mathf.Abs(n), 5), -0.2f);
                    return new Vector3(c * m * s.R, s.Y + Mathf.Sin(q * 3 + s.Phase) * 0.35f, n * m * s.R);
                }
                var p = At(a);
                var d = At(a + 0.03f * Mathf.Sign(s.Speed)) - p;
                s.T.localPosition = p;
                s.T.localRotation = Quaternion.LookRotation(d) * Quaternion.Euler(0, Mathf.Sin(time * 4 + s.Phase) * 7, 0);
            }
        }
    }
}
