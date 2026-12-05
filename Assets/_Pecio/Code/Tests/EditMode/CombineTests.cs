using NUnit.Framework;
using Pecio.Inventory;

namespace Pecio.Tests
{
    public class CombineTests
    {
        [Test]
        public void ApilarDoblonesSobranLosQueNoCaben()
        {
            var w = new TestWorld();
            var pila = w.Put("doblones", 0, 0, count: 3);
            var mano = w.Make("doblones", 4);
            var r = w.Combine.TryCombine(mano, pila, w.Grid);
            Assert.That(r.Ok && r.Kind == CombineKind.Stack);
            Assert.That(pila.Count, Is.EqualTo(5));
            Assert.That(r.Held, Is.SameAs(mano), "los 2 que sobran siguen en la mano");
            Assert.That(mano.Count, Is.EqualTo(2));
            Assert.That(r.Completed, Is.True);
        }

        [Test]
        public void ApilarTodoVaciaLaMano()
        {
            var w = new TestWorld();
            var pila = w.Put("doblones", 0, 0, count: 2);
            var r = w.Combine.TryCombine(w.Make("doblones", 2), pila, w.Grid);
            Assert.That(r.Held, Is.Null);
            Assert.That(pila.Count, Is.EqualTo(4));
        }

        [Test]
        public void UnaPilaLlenaNoAdmiteMas()
        {
            var w = new TestWorld();
            var pila = w.Put("doblones", 0, 0, count: 5);
            var r = w.Combine.TryCombine(w.Make("doblones"), pila, w.Grid);
            Assert.That(r.Denial, Is.EqualTo(CombineDenial.NotCombinable));
            Assert.That(pila.Count, Is.EqualTo(5));
        }

        [Test]
        public void EngastarGemaQueLlevasEnLaCorona()
        {
            var w = new TestWorld();
            var corona = w.Put("corona", 0, 0);
            var r = w.Combine.TryCombine(w.Make("rubi"), corona, w.Grid);
            Assert.That(r.Kind, Is.EqualTo(CombineKind.SocketIntoTarget));
            Assert.That(r.Held, Is.Null);
            Assert.That(corona.Gems, Is.EqualTo(new[] { "rubi" }));
            Assert.That(w.Valuation.ValueOf(corona), Is.EqualTo(690)); // 450 + 160 × 1,5
        }

        [Test]
        public void EngastarConLaCoronaEnLaManoQuitaLaGemaDelMaletin()
        {
            var w = new TestWorld();
            var zafiro = w.Put("zafiro", 4, 4);
            var corona = w.Make("corona");
            var r = w.Combine.TryCombine(corona, zafiro, w.Grid);
            Assert.That(r.Kind, Is.EqualTo(CombineKind.SocketIntoHeld));
            Assert.That(r.Held, Is.SameAs(corona), "la corona sigue en la mano");
            Assert.That(w.Grid.Contains(zafiro), Is.False);
            Assert.That(corona.Gems, Is.EqualTo(new[] { "zafiro" }));
        }

        [Test]
        public void LaCoronaNoAdmiteDosGemasIguales()
        {
            var w = new TestWorld();
            var corona = w.Put("corona", 0, 0, gems: new[] { "rubi" });
            var rubi = w.Make("rubi");
            var r = w.Combine.TryCombine(rubi, corona, w.Grid);
            Assert.That(r.Denial, Is.EqualTo(CombineDenial.GemAlreadySet));
            Assert.That(r.Held, Is.SameAs(rubi));
            Assert.That(corona.Gems.Count, Is.EqualTo(1));
        }

        [Test]
        public void ElIdoloSiAdmiteDosPerlasIgualesYDaElBonus()
        {
            var w = new TestWorld();
            var idolo = w.Put("idolo", 0, 0, gems: new[] { "perla" });
            var r = w.Combine.TryCombine(w.Make("perla"), idolo, w.Grid);
            Assert.That(r.Ok && r.Completed);
            Assert.That(w.Valuation.ValueOf(idolo), Is.EqualTo(1164)); // (380 + 2 × 110 × 1,8) × 1,5
            Assert.That(w.Valuation.DisplayName(idolo), Is.EqualTo("Ídolo de jade despierto"));
        }

        [Test]
        public void SinEngastesLibresSeRechaza()
        {
            var w = new TestWorld();
            var idolo = w.Put("idolo", 0, 0, gems: new[] { "perla", "perla_negra" });
            var r = w.Combine.TryCombine(w.Make("perla"), idolo, w.Grid);
            Assert.That(r.Denial, Is.EqualTo(CombineDenial.NoFreeSocket));
        }

        [Test]
        public void CoronaCompletaVale1980()
        {
            var w = new TestWorld();
            var corona = w.Put("corona", 0, 0, gems: new[] { "rubi", "zafiro" });
            var r = w.Combine.TryCombine(w.Make("esmeralda"), corona, w.Grid);
            Assert.That(r.Completed, Is.True);
            Assert.That(w.Valuation.ValueOf(corona), Is.EqualTo(1980)); // (450 + 525 × 1,5) × 1,6
            Assert.That(w.Valuation.WeightOf(corona), Is.EqualTo(1.5f).Within(1e-4));
        }

        [Test]
        public void DosFragmentosHacenUnaPiezaIncompletaEnElSitioDelDestino()
        {
            var w = new TestWorld();
            var asa = w.Put("anfora_asa", 3, 2);
            var r = w.Combine.TryCombine(w.Make("anfora_cuello"), asa, w.Grid);
            Assert.That(r.Ok && r.Kind == CombineKind.Set && !r.Completed);
            Assert.That(r.Result.Id, Is.EqualTo("anfora_inc"));
            Assert.That(r.Result.Parts, Is.EqualTo(new[] { "anfora_cuello", "anfora_asa" }));
            Assert.That((r.Result.X, r.Result.Y), Is.EqualTo((3, 2)), "ocupa el hueco del asa y la casilla de abajo");
            Assert.That(w.Grid.Contains(asa), Is.False);
            Assert.That(w.Valuation.ValueOf(r.Result), Is.EqualTo(98));
        }

        [Test]
        public void ElTercerFragmentoRestauraElAnfora()
        {
            var w = new TestWorld();
            var inc = w.Make("anfora_inc", parts: new[] { "anfora_cuello", "anfora_asa" });
            w.Grid.TryPlace(inc, 0, 0, false);
            var r = w.Combine.TryCombine(w.Make("anfora_cuerpo"), inc, w.Grid);
            Assert.That(r.Completed, Is.True);
            Assert.That(r.Result.Id, Is.EqualTo("anfora"));
            Assert.That(w.Valuation.ValueOf(r.Result), Is.EqualTo(900));
        }

        [Test]
        public void FragmentoRepetidoNoCombina()
        {
            var w = new TestWorld();
            var inc = w.Make("carta_inc", parts: new[] { "carta_a", "carta_b" });
            w.Grid.TryPlace(inc, 0, 0, false);
            Assert.That(w.Combine.Check(w.Make("carta_a"), inc), Is.EqualTo(CombineKind.None));
            Assert.That(w.Combine.Check(w.Make("carta_c"), inc), Is.EqualTo(CombineKind.Set));
        }

        [Test]
        public void SiLaPiezaUnidaNoCabeTodoQuedaIgual()
        {
            // maletín de 1×1: la carta completa (2×1) no cabe ni de pie ni tumbada
            var w = new TestWorld(1, 1);
            var a = w.Put("carta_a", 0, 0);
            var inc = w.Make("carta_inc", parts: new[] { "carta_b", "carta_c" }); // en la mano
            var r = w.Combine.TryCombine(inc, a, w.Grid);
            Assert.That(r.Denial, Is.EqualTo(CombineDenial.NoRoomForResult));
            Assert.That(w.Grid.Contains(a), Is.True);
            Assert.That((a.X, a.Y), Is.EqualTo((0, 0)));
            Assert.That(r.Held, Is.SameAs(inc));
        }

        [Test]
        public void HayCompanerosParaCombinarEnElMaletin()
        {
            var w = new TestWorld();
            var corona = w.Put("corona", 0, 0);
            var bota = w.Put("bota", 3, 0);
            Assert.That(w.Combine.HasPartnerIn(w.Grid, corona), Is.False);
            w.Put("rubi", 5, 0);
            Assert.That(w.Combine.HasPartnerIn(w.Grid, corona), Is.True);
            Assert.That(w.Combine.HasPartnerIn(w.Grid, bota), Is.False);
        }
    }
}
