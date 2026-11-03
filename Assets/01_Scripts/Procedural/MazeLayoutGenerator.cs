using System.Collections.Generic;

namespace HuellasDeLuz.Procedural
{
    /// <summary>
    /// Configuración de los muros del Archivo. Parte de un árbol de expansión aleatorio, por lo que toda celda
    /// es alcanzable por construcción, y abre pasos adicionales para que sea un lugar que explorar, no un laberinto cerrado.
    /// </summary>
    public sealed class MazeLayout
    {
        public readonly int Columns, Rows;
        /// <summary>Muro entre (c, r) y (c + 1, r). Índice r * (Columns - 1) + c.</summary>
        public readonly bool[] Vertical;
        /// <summary>Muro entre (c, r) y (c, r + 1). Índice r * Columns + c.</summary>
        public readonly bool[] Horizontal;

        public MazeLayout(int columns, int rows)
        {
            Columns = columns;
            Rows = rows;
            Vertical = new bool[(columns - 1) * rows];
            Horizontal = new bool[columns * (rows - 1)];
            for (int i = 0; i < Vertical.Length; i++)
                Vertical[i] = true;
            for (int i = 0; i < Horizontal.Length; i++)
                Horizontal[i] = true;
        }

        public int VerticalIndex(int c, int r) => r * (Columns - 1) + c;
        public int HorizontalIndex(int c, int r) => r * Columns + c;

        /// <summary>Número de celdas alcanzables desde una celda (búsqueda en anchura).</summary>
        public int ReachableFrom(int startColumn, int startRow)
        {
            var seen = new bool[Columns * Rows];
            var queue = new Queue<(int c, int r)>();
            queue.Enqueue((startColumn, startRow));
            seen[startRow * Columns + startColumn] = true;
            int count = 0;
            while (queue.Count > 0)
            {
                (int c, int r) = queue.Dequeue();
                count++;
                void Visit(int nc, int nr)
                {
                    if (!seen[nr * Columns + nc])
                    {
                        seen[nr * Columns + nc] = true;
                        queue.Enqueue((nc, nr));
                    }
                }
                if (c + 1 < Columns && !Vertical[VerticalIndex(c, r)]) Visit(c + 1, r);
                if (c > 0 && !Vertical[VerticalIndex(c - 1, r)]) Visit(c - 1, r);
                if (r + 1 < Rows && !Horizontal[HorizontalIndex(c, r)]) Visit(c, r + 1);
                if (r > 0 && !Horizontal[HorizontalIndex(c, r - 1)]) Visit(c, r - 1);
            }
            return count;
        }
    }

    public static class MazeLayoutGenerator
    {
        public static MazeLayout Generate(int columns, int rows, int seed, float openness)
        {
            var random = new System.Random(seed);
            var layout = new MazeLayout(columns, rows);
            var visited = new bool[columns * rows];
            var stack = new Stack<(int c, int r)>();
            stack.Push((random.Next(columns), random.Next(rows)));
            visited[stack.Peek().r * columns + stack.Peek().c] = true;

            var options = new List<(int c, int r)>(4);
            while (stack.Count > 0)
            {
                (int c, int r) = stack.Peek();
                options.Clear();
                if (c + 1 < columns && !visited[r * columns + c + 1]) options.Add((c + 1, r));
                if (c > 0 && !visited[r * columns + c - 1]) options.Add((c - 1, r));
                if (r + 1 < rows && !visited[(r + 1) * columns + c]) options.Add((c, r + 1));
                if (r > 0 && !visited[(r - 1) * columns + c]) options.Add((c, r - 1));

                if (options.Count == 0)
                {
                    stack.Pop();
                    continue;
                }

                (int nc, int nr) = options[random.Next(options.Count)];
                if (nc != c)
                    layout.Vertical[layout.VerticalIndex(System.Math.Min(c, nc), r)] = false;
                else
                    layout.Horizontal[layout.HorizontalIndex(c, System.Math.Min(r, nr))] = false;
                visited[nr * columns + nc] = true;
                stack.Push((nc, nr));
            }

            for (int i = 0; i < layout.Vertical.Length; i++)
                if (random.NextDouble() < openness)
                    layout.Vertical[i] = false;
            for (int i = 0; i < layout.Horizontal.Length; i++)
                if (random.NextDouble() < openness)
                    layout.Horizontal[i] = false;
            return layout;
        }
    }
}
