using System.Collections.Generic;
using NUnit.Framework;
using Pecio.Data;
using Pecio.Market;
using Pecio.UI.Logic;

namespace Pecio.Tests
{
    public class CaseSessionTests
    {
        static (TestWorld w, CaseSession s, List<CaseFeedback> fb) Make(int cols = 6, int rows = 5, CaseMode mode = CaseMode.View)
        {
            var w = new TestWorld(cols, rows);
            var s = new CaseSession(w.Catalog, w.Grid, w.Valuation, w.Combine, w.Market, new Purse { Gold = 100, Debt = 6000 });
            var fb = new List<CaseFeedback>();
            s.Feedback += fb.Add;
            s.Open(mode);
            return (w, s, fb);
        }

        [Test]
        public void ArrastrarYSoltarEnUnHueco()
        {
            var (w, s, _) = Make();
            var lingote = w.Put("lingote", 0, 0);
            Assert.That(s.PickUp(lingote), Is.True);
            Assert.That(w.Grid.Contains(lingote), Is.False);
            // puntero en (4,2.5): el lingote 2×1 queda centrado → esquina en (3,2)
            var p = s.PreviewPointer(4f, 2.5f);
            Assert.That((p.Kind, p.X, p.Y), Is.EqualTo((DropKind.Place, 3, 2)));
            Assert.That(s.DropAtPointer(4f, 2.5f), Is.True);
            Assert.That((lingote.X, lingote.Y), Is.EqualTo((3, 2)));
            Assert.That(s.Held, Is.Null);
            Assert.That(s.Selected, Is.SameAs(lingote));
        }

        [Test]
        public void FueraDeLaCuadriculaNoCaeYSeDevuelve()
        {
            var (w, s, _) = Make();
            var perla = w.Put("perla", 2, 2);
            s.PickUp(perla);
            Assert.That(s.PreviewPointer(-1f, 2f).Kind, Is.EqualTo(DropKind.Out));
            Assert.That(s.DropAtPointer(-1f, 2f), Is.False);
            s.ReturnHeld();
            Assert.That((perla.X, perla.Y, w.Grid.Contains(perla)), Is.EqualTo((2, 2, true)));
        }

        [Test]
        public void SoltarEncimaDeAlgoQueNoCombinaSeRechaza()
        {
            var (w, s, fb) = Make();
            w.Put("bota", 0, 0);
            var perla = w.Make("perla");
            s.Open(CaseMode.Pickup, perla);
            var p = s.PreviewPointer(0.5f, 0.5f);
            Assert.That(p.Kind, Is.EqualTo(DropKind.Block));
            Assert.That(s.DropAtPointer(0.5f, 0.5f), Is.False);
            Assert.That(fb[fb.Count - 1].Shake, Is.True);
            Assert.That(s.Held, Is.SameAs(perla));
        }

        [Test]
        public void SoltarUnaGemaSobreLaCoronaLaEngasta()
        {
            var (w, s, fb) = Make();
            var corona = w.Put("corona", 0, 0);
            s.Open(CaseMode.Pickup, w.Make("rubi"));
            var p = s.PreviewPointer(1.2f, 1.7f);
            Assert.That(p.Kind, Is.EqualTo(DropKind.Combine));
            Assert.That(p.Target, Is.SameAs(corona));
            s.DropAtPointer(1.2f, 1.7f);
            Assert.That(corona.Gems, Is.EqualTo(new[] { "rubi" }));
            Assert.That(s.Held, Is.Null);
            Assert.That(fb[fb.Count - 1].Toast, Is.EqualTo("Rubí engastado. Tasación: 690"));
        }

        [Test]
        public void CoronaCompletaDaElLogro()
        {
            var (w, s, _) = Make();
            var flags = new List<string>();
            s.FlagEarned += flags.Add;
            w.Put("corona", 0, 0, gems: new[] { "rubi", "zafiro" });
            s.Open(CaseMode.Pickup, w.Make("esmeralda"));
            s.DropAtPointer(0.5f, 0.5f);
            Assert.That(flags, Is.EqualTo(new[] { "corona" }));
        }

        [Test]
        public void ConMandoSeCogeSeMueveYSeSuelta()
        {
            var (w, s, _) = Make();
            var idolo = w.Put("idolo", 0, 0); // 1×2
            s.Confirm();                      // coge lo que hay en (0,0)
            Assert.That(s.Held, Is.SameAs(idolo));
            s.MoveCursor(10, 10);             // se queda dentro: x ≤ 5, y ≤ 3
            Assert.That((s.CursorX, s.CursorY), Is.EqualTo((5, 3)));
            s.Rotate();                       // ahora 2×1: el cursor se ajusta a x ≤ 4
            Assert.That((s.CursorX, s.CursorY), Is.EqualTo((4, 3)));
            s.Confirm();
            Assert.That((idolo.X, idolo.Y, idolo.Rotated), Is.EqualTo((4, 3, true)));
        }

        [Test]
        public void CancelarDevuelveLaPiezaYSiNoHayNadaCierra()
        {
            var (w, s, _) = Make();
            var perla = w.Put("perla", 3, 3);
            s.MoveCursor(3, 3);
            s.Confirm();
            s.MoveCursor(-2, -2);
            Assert.That(s.Cancel(), Is.True);
            Assert.That((perla.X, perla.Y), Is.EqualTo((3, 3)));
            Assert.That(s.Cancel(), Is.False);
        }

        [Test]
        public void AlCerrarLaPiezaDelFondoBuscaHuecoOSeQuedaEnElMar()
        {
            var (w, s, _) = Make(1, 1);
            var dropped = new List<string>();
            s.DroppedToWorld += it => dropped.Add(it.Id);
            w.Put("perla", 0, 0);
            s.Open(CaseMode.Pickup, w.Make("rubi"));
            s.Close();
            Assert.That(dropped, Is.EqualTo(new[] { "rubi" }));
            Assert.That(s.IsOpen, Is.False);
        }

        [Test]
        public void LasPiezasValiosasPidenConfirmacionParaTirarlas()
        {
            var (w, s, _) = Make();
            var dropped = new List<string>();
            s.DroppedToWorld += it => dropped.Add(it.Id);
            var caliz = w.Put("caliz", 0, 0);   // 420
            s.Select(caliz);
            s.DiscardCurrent();
            Assert.That(s.DiscardArmed, Is.SameAs(caliz));
            Assert.That(dropped, Is.Empty);
            s.DiscardCurrent();
            Assert.That(dropped, Is.EqualTo(new[] { "caliz" }));
            Assert.That(w.Grid.Items, Is.Empty);

            var bota = w.Put("bota", 0, 0);     // 3: sin confirmar
            s.Select(bota);
            s.DiscardCurrent();
            Assert.That(dropped, Is.EqualTo(new[] { "caliz", "bota" }));
        }

        [Test]
        public void VenderTodoPideConfirmacion()
        {
            var (w, s, _) = Make(mode: CaseMode.Shop);
            w.Market.SetDay(ItemCategory.Junk, new string[0]);
            w.Put("perla", 0, 0); w.Put("lingote", 1, 0);
            s.SellAll();
            Assert.That(s.SellAllArmed, Is.True);
            Assert.That(s.Purse.Gold, Is.EqualTo(100));
            s.SellAll();
            Assert.That(s.Purse.Gold, Is.EqualTo(100 + 110 + 260));
            Assert.That(w.Grid.Items, Is.Empty);
        }

        [Test]
        public void LimpiarLaConcrecionDejaLoQueSaleEnSuSitio()
        {
            var (w, s, fb) = Make(mode: CaseMode.Shop);
            var conc = w.Put("concrecion", 2, 1);
            s.Select(conc);
            s.CleanCurrent(new FixedRandom(new[] { 0.7 }));   // brújula
            Assert.That(s.Selected.Id, Is.EqualTo("brujula"));
            Assert.That((s.Selected.X, s.Selected.Y), Is.EqualTo((2, 1)));
            Assert.That(s.Purse.Gold, Is.EqualTo(60));
            Assert.That(fb[fb.Count - 1].Toast, Is.EqualTo("¡Dentro había: Brújula de latón!"));
        }

        [Test]
        public void NoSeVendeFueraDeLaLonja()
        {
            var (w, s, _) = Make();
            s.Select(w.Put("perla", 0, 0));
            Assert.That(s.CanSell, Is.False);
            s.SellCurrent();
            Assert.That(w.Grid.Items.Count, Is.EqualTo(1));
        }

        [TestCase("corona", "rubí, zafiro o esmeralda")]
        [TestCase("perla", "Ídolo de jade")]
        [TestCase("anfora_asa", "cuello de ánfora o cuerpo de ánfora")]
        [TestCase("doblones", "otros doblones (pila de 5)")]
        [TestCase("bota", null)]
        public void PistasDeCombinacion(string id, string expected)
        {
            var (w, s, _) = Make();
            Assert.That(s.CombineHint(w.Make(id)), Is.EqualTo(expected));
        }

        [TestCase(0, "0")]
        [TestCase(950, "950")]
        [TestCase(1980, "1.980")]
        [TestCase(1234567, "1.234.567")]
        public void FormatoDeOro(int n, string s) => Assert.That(CaseSession.Gold(n), Is.EqualTo(s));
    }
}
