// Pecio — el registro de la sesión de pruebas (telemetry.js): cada cosa que pasa con su minuto, día y hora del
// juego, las pausas largas, el oro cada minuto y el informe final (en texto para leerlo y en JSON para guardarlo).
// Solo en memoria. Sin Unity: el tiempo real lo avanza quien juega (Advance).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Pecio.Core.Logic
{
    public sealed class Telemetry
    {
        public sealed class Event
        {
            /// <summary>Segundos desde que empezó la sesión (con una décima).</summary>
            public double T;
            public int Day;
            /// <summary>Hora del juego, «08:38».</summary>
            public string Hour;
            public string Type;
            public readonly List<KeyValuePair<string, object>> Data = new List<KeyValuePair<string, object>>();

            public object this[string key]
            {
                get { foreach (var kv in Data) if (kv.Key == key) return kv.Value; return null; }
            }
        }

        public readonly struct Snapshot
        {
            public readonly double T;
            public readonly int Gold, Debt, Inv;
            public Snapshot(double t, int gold, int debt, int inv) { T = t; Gold = gold; Debt = debt; Inv = inv; }
        }

        /// <summary>Más de esto sin tocar nada cuenta como pausa larga.</summary>
        public const double IdleGap = 15;
        /// <summary>Cada cuánto se apunta el oro (s).</summary>
        public const double SnapshotEvery = 60;

        readonly Func<int> day;
        readonly Func<string> hour;
        readonly List<Event> events = new List<Event>();
        readonly List<Snapshot> snaps = new List<Snapshot>();
        double now, lastInput, idle, caseTime, snapWait = SnapshotEvery;
        double? caseOpenAt, diveAt;
        int idleCount;

        public IReadOnlyList<Event> Events => events;
        public IReadOnlyList<Snapshot> Snapshots => snaps;
        /// <summary>Segundos reales desde el principio (sin redondear).</summary>
        public double Now => now;

        public Telemetry(Func<int> day = null, Func<string> hour = null)
        {
            this.day = day ?? (() => 1);
            this.hour = hour ?? (() => "");
        }

        /// <summary>Avanza el reloj real (también con el juego parado).</summary>
        public void Advance(double dt) { now += dt; }

        double Stamp => Math.Floor(now * 10 + 0.5) / 10; // Math.round de JS

        public Event Log(string type, params (string Key, object Value)[] data)
        {
            var e = new Event { T = Stamp, Day = day(), Hour = hour(), Type = type };
            foreach (var (k, v) in data) e.Data.Add(new KeyValuePair<string, object>(k, v));
            events.Add(e);
            if (type == "case_open") caseOpenAt = now;
            if (type == "case_close" && caseOpenAt.HasValue) { caseTime += now - caseOpenAt.Value; caseOpenAt = null; }
            if (type == "dive_start") diveAt = now;
            return e;
        }

        /// <summary>Segundos de la inmersión en curso (con una décima).</summary>
        public double DiveSeconds => diveAt.HasValue ? Math.Floor((now - diveAt.Value) * 10 + 0.5) / 10 : 0;

        /// <summary>El jugador tocó algo (tecla, clic, mando). Si llevaba más de 15 s quieto, apunta la pausa.</summary>
        public void Input()
        {
            double gap = now - lastInput;
            if (gap > IdleGap)
            {
                idle += gap; idleCount++;
                Log("idle", ("s", (int)Math.Floor(gap + 0.5)));
            }
            lastInput = now;
        }

        /// <summary>Apunta el oro, la deuda y lo que vale el maletín una vez por minuto (dt real).</summary>
        public bool StepSnapshot(double dt, int gold, int debt, int caseValue)
        {
            snapWait -= dt;
            if (snapWait > 0) return false;
            snapWait = SnapshotEvery;
            snaps.Add(new Snapshot(Stamp, gold, debt, caseValue));
            return true;
        }

        // ---------------------------------------------------------------- informe

        public sealed class Summary
        {
            public double Duracion;
            public int Dias, Oro, Deuda, GanadoEnVentas, DeudaPagada;
            public double? PrimeraInmersion, PrimeraRecogida, PrimeraCombinacion, PrimeraVenta, PrimeraMejora;
            public int Inmersiones, DuracionMediaInmersion, SinAire, InmersionesVacias, Recogidos, DevueltosAlMar,
                Combinaciones, Ventas, EncargosCumplidos, ConcrecionesLimpiadas, Rafagas, Botellas, MapasDeBotellaEncontrados,
                Mordiscos, TiempoEnMaletin, PausasLargas, TiempoParado;
            public List<string> Mejoras = new List<string>(), ZonasVisitadas = new List<string>();
            public bool Gano;
        }

        IEnumerable<Event> Of(string type) => events.Where(e => e.Type == type);
        double? First(string type, Func<Event, bool> f = null) { var e = events.FirstOrDefault(x => x.Type == type && (f == null || f(x))); return e?.T; }
        static double Num(object o) => o == null ? 0 : Convert.ToDouble(o, CultureInfo.InvariantCulture);

        public Summary Report(int dayNow, int gold, int debt, bool won)
        {
            var dives = Of("dive_end").ToList();
            var sells = Of("sell").ToList();
            var s = new Summary
            {
                Duracion = Stamp, Dias = dayNow, Oro = gold, Deuda = debt,
                GanadoEnVentas = (int)sells.Sum(e => Num(e["price"])),
                DeudaPagada = (int)Of("pay").Sum(e => Num(e["v"])),
                PrimeraInmersion = First("dive_start"), PrimeraRecogida = First("pickup"), PrimeraCombinacion = First("combine"),
                PrimeraVenta = First("sell"), PrimeraMejora = First("upgrade"),
                Inmersiones = dives.Count,
                DuracionMediaInmersion = dives.Count > 0 ? (int)Math.Floor(dives.Sum(e => Num(e["dur"])) / dives.Count + 0.5) : 0,
                SinAire = dives.Count(e => (e["why"] as string) == "air"),
                InmersionesVacias = dives.Count(e => Num(e["n"]) == 0),
                Recogidos = Of("pickup").Count(), DevueltosAlMar = Of("drop").Count(),
                Combinaciones = Of("combine").Count(), Ventas = sells.Count, EncargosCumplidos = sells.Count(e => e["order"] != null),
                ConcrecionesLimpiadas = Of("clean").Count(),
                Rafagas = Of("gust").Count(), Botellas = Of("bottle").Count(),
                MapasDeBotellaEncontrados = Of("pickup").Count(e => e["bm"] != null),
                Mordiscos = Of("bite").Count(),
                TiempoEnMaletin = (int)Math.Floor(caseTime + 0.5), PausasLargas = idleCount, TiempoParado = (int)Math.Floor(idle + 0.5),
                Gano = won,
            };
            foreach (var e in Of("upgrade")) s.Mejoras.Add($"{e["k"]}{e["lvl"]}");
            foreach (var e in Of("zone")) if (e["z"] is string z && !s.ZonasVisitadas.Contains(z)) s.ZonasVisitadas.Add(z);
            return s;
        }

        /// <summary>«m:ss», o «—» si no pasó.</summary>
        public static string Mmss(double? s)
        {
            if (s == null) return "—";
            int m = (int)Math.Floor(s.Value / 60);
            int sec = (int)Math.Floor(s.Value % 60 + 0.5);
            return $"{m}:{sec:00}";
        }

        /// <summary>El resumen en seis líneas, como el panel de informe del prototipo.</summary>
        public static string ReportText(Summary s)
        {
            var b = new StringBuilder();
            b.Append($"Sesión de {Mmss(s.Duracion)} · día {s.Dias} · {(s.Gano ? "deuda saldada" : $"deuda pendiente {s.Deuda}")}\n");
            b.Append($"Primera inmersión {Mmss(s.PrimeraInmersion)} · primera recogida {Mmss(s.PrimeraRecogida)} · primera combinación {Mmss(s.PrimeraCombinacion)} · primera venta {Mmss(s.PrimeraVenta)}\n");
            b.Append($"{s.Inmersiones} inmersiones (media {s.DuracionMediaInmersion} s, {s.SinAire} sin aire, {s.InmersionesVacias} vacías) · {s.Mordiscos} mordiscos\n");
            b.Append($"{s.Rafagas} ráfagas · {s.Botellas} botellas · {s.Recogidos} recogidos · {s.Combinaciones} combinaciones · {s.Ventas} ventas ({s.EncargosCumplidos} encargos) · {s.GanadoEnVentas} doblones ganados\n");
            b.Append($"Mejoras: {(s.Mejoras.Count > 0 ? string.Join(", ", s.Mejoras) : "ninguna")} · zonas: {(s.ZonasVisitadas.Count > 0 ? string.Join(", ", s.ZonasVisitadas) : "ninguna")}\n");
            b.Append($"{s.TiempoEnMaletin} s en el maletín · {s.PausasLargas} pausas de más de 15 s ({s.TiempoParado} s parado)");
            return b.ToString();
        }

        /// <summary>El informe completo en JSON, con las mismas claves que el del prototipo.</summary>
        public string ReportJson(Summary s)
        {
            var w = new StringBuilder();
            w.Append("{\"resumen\":{");
            var fields = new List<(string, object)>
            {
                ("version", 1), ("duracion", s.Duracion), ("dias", s.Dias), ("oro", s.Oro), ("deuda", s.Deuda),
                ("ganado_en_ventas", s.GanadoEnVentas), ("deuda_pagada", s.DeudaPagada),
                ("primera_inmersion", s.PrimeraInmersion), ("primera_recogida", s.PrimeraRecogida),
                ("primera_combinacion", s.PrimeraCombinacion), ("primera_venta", s.PrimeraVenta), ("primera_mejora", s.PrimeraMejora),
                ("inmersiones", s.Inmersiones), ("duracion_media_inmersion", s.DuracionMediaInmersion), ("sin_aire", s.SinAire),
                ("inmersiones_vacias", s.InmersionesVacias), ("recogidos", s.Recogidos), ("devueltos_al_mar", s.DevueltosAlMar),
                ("combinaciones", s.Combinaciones), ("ventas", s.Ventas), ("encargos_cumplidos", s.EncargosCumplidos),
                ("concreciones_limpiadas", s.ConcrecionesLimpiadas), ("mejoras", s.Mejoras), ("rafagas", s.Rafagas),
                ("botellas", s.Botellas), ("mapas_de_botella_encontrados", s.MapasDeBotellaEncontrados), ("mordiscos", s.Mordiscos),
                ("zonas_visitadas", s.ZonasVisitadas), ("tiempo_en_maletin", s.TiempoEnMaletin), ("pausas_largas", s.PausasLargas),
                ("tiempo_parado", s.TiempoParado), ("gano", s.Gano),
            };
            Fields(w, fields);
            w.Append("},\"oro_por_minuto\":[");
            for (int i = 0; i < snaps.Count; i++)
            {
                if (i > 0) w.Append(',');
                var p = snaps[i];
                w.Append('{'); Fields(w, new List<(string, object)> { ("t", p.T), ("gold", p.Gold), ("debt", p.Debt), ("inv", p.Inv) }); w.Append('}');
            }
            w.Append("],\"eventos\":[");
            for (int i = 0; i < events.Count; i++)
            {
                if (i > 0) w.Append(',');
                var e = events[i];
                var f = new List<(string, object)> { ("t", e.T), ("d", e.Day), ("h", e.Hour), ("type", e.Type) };
                foreach (var kv in e.Data) f.Add((kv.Key, kv.Value));
                w.Append('{'); Fields(w, f); w.Append('}');
            }
            w.Append("]}");
            return w.ToString();
        }

        static void Fields(StringBuilder w, List<(string Key, object Value)> fields)
        {
            for (int i = 0; i < fields.Count; i++)
            {
                if (i > 0) w.Append(',');
                Str(w, fields[i].Key); w.Append(':'); Value(w, fields[i].Value);
            }
        }

        static void Value(StringBuilder w, object v)
        {
            switch (v)
            {
                case null: w.Append("null"); break;
                case bool b: w.Append(b ? "true" : "false"); break;
                case string s: Str(w, s); break;
                case IEnumerable<string> list:
                    w.Append('[');
                    bool first = true;
                    foreach (var s in list) { if (!first) w.Append(','); first = false; Str(w, s); }
                    w.Append(']');
                    break;
                case double d: w.Append(d.ToString("R", CultureInfo.InvariantCulture)); break;
                case float f: w.Append(((double)f).ToString("R", CultureInfo.InvariantCulture)); break;
                default: w.Append(Convert.ToString(v, CultureInfo.InvariantCulture)); break;
            }
        }

        static void Str(StringBuilder w, string s)
        {
            w.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': w.Append("\\\""); break;
                    case '\\': w.Append("\\\\"); break;
                    case '\n': w.Append("\\n"); break;
                    case '\r': w.Append("\\r"); break;
                    case '\t': w.Append("\\t"); break;
                    default:
                        if (c < 0x20) w.Append("\\u").Append(((int)c).ToString("x4"));
                        else w.Append(c);
                        break;
                }
            }
            w.Append('"');
        }
    }
}
