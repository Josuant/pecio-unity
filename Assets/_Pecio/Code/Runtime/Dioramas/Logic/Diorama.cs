// Pecio — un diorama: una caja cuadrada con su propio mundo, en una cuadrícula de celdas. Cada celda tiene un suelo, si
// la ocupa algo macizo (una casa) y cuánta agua hay encima; en cada cara entre dos celdas, la velocidad del agua.
// Coordenadas locales en metros, con el centro de la caja en (0, 0), x a la derecha y z hacia el fondo (las de Unity).
// Aquí solo están los datos: la mesa que las junta y mueve el agua es DioramaTable.
using System;

namespace Pecio.Dioramas.Logic
{
    /// <summary>Los cuatro lados de una caja. El opuesto de cada uno es (lado + 2) % 4.</summary>
    public enum Side { East = 0, North = 1, West = 2, South = 3 }

    public sealed class Diorama
    {
        /// <summary>Celdas por lado, metros por lado y metros por celda.</summary>
        public const int N = 48;
        public const double Size = 16, Half = Size / 2, Cell = Size / N, CellArea = Cell * Cell;
        /// <summary>Por debajo de esto una celda está seca.</summary>
        public const double Dry = 0.004;

        public readonly string Name;
        public readonly double[] Ground = new double[N * N];
        public readonly double[] Water = new double[N * N];
        public readonly bool[] Solid = new bool[N * N];
        /// <summary>Velocidad en las caras: VX[(N+1)·j + i] es la cara oeste de la celda (i, j); VZ[N·j + i], la sur.</summary>
        internal readonly double[] VX = new double[(N + 1) * N], VZ = new double[N * (N + 1)];
        internal readonly double[] QX = new double[(N + 1) * N], QZ = new double[N * (N + 1)];

        /// <summary>Metros de agua por segundo que se lleva el desagüe en cada celda (las alcantarillas de la ciudad).</summary>
        public readonly double[] Drain = new double[N * N];

        /// <summary>
        /// Lo que el fondo que se ve está por debajo del suelo de la simulación, en metros: el agua quieta de lo hondo del
        /// mar. Ni corre ni cuenta en el volumen: así el mar puede ser hondo sin que inunde más a los demás.
        /// </summary>
        public readonly double[] Below = new double[N * N];

        /// <summary>El subsuelo, adonde va lo que se traga Drain (null: no tiene, y lo tragado desaparece).</summary>
        public Cave Cave;

        /// <summary>Cuánta agua se puede beber el suelo de cada celda, en metros (la arena del desierto), y la que lleva.</summary>
        public readonly double[] Capacity = new double[N * N], Soaked = new double[N * N];

        /// <summary>
        /// Lo que lleva Flora en cada celda: el verdor, su fuego, el calor que le llega, la ceniza, la humedad propia del
        /// suelo y la que le ha dejado el agua hace poco (todo de 0 a 1).
        /// </summary>
        public readonly double[] Plant = new double[N * N], PlantFire = new double[N * N], PlantHeat = new double[N * N],
            Ash = new double[N * N], Moist = new double[N * N], Damp = new double[N * N];

        /// <summary>Dónde está el centro de la caja en la mesa y adónde va.</summary>
        public double X, Z, TargetX, TargetZ;
        /// <summary>Velocidad de la caja en la mesa: el agua de dentro lo nota.</summary>
        public double SpeedX, SpeedZ;
        internal double AccX, AccZ;

        /// <summary>Con qué caja está unido cada lado (null: con ninguna) y cuánto se ha abierto la pared (0 a 1).</summary>
        public readonly Diorama[] Link = new Diorama[4];
        public readonly double[] Open = new double[4];

        public Diorama(string name, double x, double z)
        {
            Name = name;
            X = TargetX = x; Z = TargetZ = z;
        }

        public static int At(int i, int j) => j * N + i;
        public static double Center(int i) => (i + 0.5) * Cell - Half;
        /// <summary>La celda en la que cae una coordenada local (sin salirse de la caja).</summary>
        public static int Index(double local) => Math.Max(0, Math.Min(N - 1, (int)Math.Floor((local + Half) / Cell)));

        public double Volume
        {
            get { double s = 0; foreach (double w in Water) s += w; return s * CellArea; }
        }

        /// <summary>Llena la caja hasta una altura: el agua cubre lo que quede por debajo.</summary>
        public void Fill(double level)
        {
            for (int c = 0; c < Water.Length; c++) Water[c] = Solid[c] ? 0 : Math.Max(0, level - Ground[c]);
        }

        /// <summary>Velocidad del agua en el centro de una celda.</summary>
        public void Flow(int i, int j, out double vx, out double vz)
        {
            vx = (VX[j * (N + 1) + i] + VX[j * (N + 1) + i + 1]) / 2;
            vz = (VZ[j * N + i] + VZ[(j + 1) * N + i]) / 2;
        }

        /// <summary>La celda (i, j), que puede caer un paso fuera de la caja si ese lado está abierto.</summary>
        internal bool Neighbour(int i, int j, out Diorama box, out int cell)
        {
            box = this; cell = -1;
            bool inX = i >= 0 && i < N, inZ = j >= 0 && j < N;
            if (inX && inZ) { cell = At(i, j); return true; }
            if (inX == inZ) return false; // la esquina: solo se juntan los lados
            var s = !inX ? (i < 0 ? Side.West : Side.East) : j < 0 ? Side.South : Side.North;
            if (Open[(int)s] <= 0 || Link[(int)s] == null) return false;
            box = Link[(int)s];
            cell = At((i + N) % N, (j + N) % N);
            return true;
        }

        /// <summary>
        /// Lo que necesita la vista en el vértice (i, j) de la malla del agua, i y j de 0 a N: la altura de la superficie,
        /// el agua que hay y lo deprisa que corre. Es la media de las celdas de alrededor, también las de la caja de al
        /// lado si la pared está abierta, y por eso las dos mallas coinciden en la unión.
        /// </summary>
        public void Vertex(int i, int j, out double y, out double depth, out double speed)
        {
            double hs = 0, ds = 0, gs = 0, vs = 0;
            int wet = 0, free = 0;
            for (int dj = -1; dj <= 0; dj++)
                for (int di = -1; di <= 0; di++)
                {
                    if (!Neighbour(i + di, j + dj, out var b, out int c) || b.Solid[c]) continue;
                    free++;
                    gs += b.Ground[c];
                    if (b.Water[c] <= Dry) continue;
                    wet++;
                    hs += b.Ground[c] + b.Water[c]; ds += b.Water[c];
                    b.Flow(c % N, c / N, out double vx, out double vz);
                    vs += Math.Sqrt(vx * vx + vz * vz);
                }
            if (wet > 0) { y = hs / wet; depth = ds / free; speed = vs / wet; }
            else { y = free > 0 ? gs / free - 0.03 : 0; depth = 0; speed = 0; }
        }
    }
}
