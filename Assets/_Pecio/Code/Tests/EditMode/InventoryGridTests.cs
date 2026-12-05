using NUnit.Framework;

namespace Pecio.Tests
{
    public class InventoryGridTests
    {
        [Test]
        public void ElCatalogoTraeLos26Tesoros()
        {
            var w = new TestWorld();
            Assert.That(w.Catalog.All.Count, Is.EqualTo(26));
            Assert.That(w.Catalog.SocketRuleFor("corona").Max, Is.EqualTo(3));
            Assert.That(w.Catalog.StackMax("doblones"), Is.EqualTo(5));
            Assert.That(w.Catalog.StackMax("perla"), Is.EqualTo(1));
        }

        [Test]
        public void NoCabeFueraDeLosBordes()
        {
            var w = new TestWorld(6, 5);
            var cofre = w.Make("cofre"); // 3×2
            Assert.That(w.Grid.Fits(cofre, 3, 3, false), Is.True);
            Assert.That(w.Grid.Fits(cofre, 4, 3, false), Is.False, "se sale por la derecha");
            Assert.That(w.Grid.Fits(cofre, 3, 4, false), Is.False, "se sale por abajo");
            Assert.That(w.Grid.Fits(cofre, -1, 0, false), Is.False);
            Assert.That(w.Grid.Fits(cofre, 4, 2, true), Is.True, "girado mide 2×3");
        }

        [Test]
        public void NoSeSolapanPeroSeIgnoraASiMisma()
        {
            var w = new TestWorld();
            var corona = w.Put("corona", 0, 0);   // 2×2
            var lingote = w.Make("lingote");     // 2×1
            Assert.That(w.Grid.Fits(lingote, 1, 1, false), Is.False);
            Assert.That(w.Grid.Fits(lingote, 2, 1, false), Is.True);
            Assert.That(w.Grid.Fits(corona, 1, 0, false), Is.True, "moverla una casilla solapa consigo misma: vale");
        }

        [Test]
        public void ItemAtDevuelveLaPiezaEnCualquierCasillaQueOcupa()
        {
            var w = new TestWorld();
            var idolo = w.Put("idolo", 2, 1, rotated: true); // 1×2 girado → 2×1
            Assert.That(w.Grid.ItemAt(2, 1), Is.SameAs(idolo));
            Assert.That(w.Grid.ItemAt(3, 1), Is.SameAs(idolo));
            Assert.That(w.Grid.ItemAt(2, 2), Is.Null);
        }

        [Test]
        public void GirarEnSitioSoloSiHayHueco()
        {
            var w = new TestWorld();
            var lingote = w.Put("lingote", 0, 0);   // 2×1
            Assert.That(w.Grid.TryRotateInPlace(lingote), Is.True);
            Assert.That((lingote.FootW, lingote.FootH), Is.EqualTo((1, 2)));
            w.Put("perla", 1, 0);
            Assert.That(w.Grid.TryRotateInPlace(lingote), Is.False, "volver a 2×1 chocaría con la perla en (1,0)");
            Assert.That(lingote.Rotated, Is.True);
        }

        [Test]
        public void GirarEnSitioFallaSiChoca()
        {
            var w = new TestWorld();
            var lingote = w.Put("lingote", 0, 0);   // ocupa (0,0) y (1,0)
            w.Put("perla", 0, 1);
            Assert.That(w.Grid.TryRotateInPlace(lingote), Is.False);
            Assert.That(lingote.Rotated, Is.False);
        }

        [Test]
        public void LasPiezasCuadradasNoGiran()
        {
            var w = new TestWorld();
            var corona = w.Put("corona", 0, 0);
            Assert.That(w.Grid.TryRotateInPlace(corona), Is.False);
            Assert.That(corona.Rotated, Is.False);
        }

        [Test]
        public void AutocolocarPruebaElOtroGiroSiNoCabe()
        {
            var w = new TestWorld(2, 3);
            var lingote = w.Make("lingote");   // 2×1
            w.Put("perla", 1, 0); w.Put("perla", 1, 1); w.Put("perla", 1, 2);
            Assert.That(w.Grid.AutoPlace(lingote), Is.True);
            Assert.That((lingote.X, lingote.Y, lingote.Rotated), Is.EqualTo((0, 0, true)));
        }

        [Test]
        public void OrdenarDejaTodoComoEstabaSiNoCabe()
        {
            // 4×3 lleno a mano: el cofre de pie a la derecha, la corona y el lingote a la izquierda.
            // Al ordenar, el cofre (lo más grande) se tumba arriba a la izquierda y la corona ya no cabe.
            var w = new TestWorld(4, 3);
            var cofre = w.Put("cofre", 2, 0, rotated: true);
            var corona = w.Put("corona", 0, 1);
            var lingote = w.Put("lingote", 0, 0);
            Assert.That(w.Grid.SortBySize(), Is.False);
            Assert.That((cofre.X, cofre.Y, cofre.Rotated), Is.EqualTo((2, 0, true)));
            Assert.That((corona.X, corona.Y, corona.Rotated), Is.EqualTo((0, 1, false)));
            Assert.That((lingote.X, lingote.Y, lingote.Rotated), Is.EqualTo((0, 0, false)));
            Assert.That(w.Grid.Items.Count, Is.EqualTo(3));
        }

        [Test]
        public void OrdenarColocaPrimeroLoGrande()
        {
            var w = new TestWorld();
            w.Put("perla", 0, 0);
            var cofre = w.Put("cofre", 3, 3);
            Assert.That(w.Grid.SortBySize(), Is.True);
            Assert.That((cofre.X, cofre.Y), Is.EqualTo((0, 0)));
        }

        [Test]
        public void AmpliarElMaletinNoSacaNada()
        {
            var w = new TestWorld();
            w.Put("cofre", 3, 3);
            Assert.That(w.Grid.Resize(8, 6), Is.Empty);
            Assert.That(w.Grid.Fits(w.Make("lingote"), 6, 5, false), Is.True);
        }
    }
}
