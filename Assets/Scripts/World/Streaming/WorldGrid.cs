using System;
using UnityEngine;

namespace Guliston.World.Streaming
{
    /// <summary>
    /// Chunk to'ridagi mantiqiy koordinata (X - g'arbdan sharqqa, Z - janubdan shimolga).
    /// </summary>
    [Serializable]
    public struct GridPosition : IEquatable<GridPosition>
    {
        public int X;
        public int Z;

        public GridPosition(int x, int z)
        {
            X = x;
            Z = z;
        }

        public bool Equals(GridPosition other)
        {
            return X == other.X && Z == other.Z;
        }

        public override bool Equals(object obj)
        {
            return obj is GridPosition && Equals((GridPosition)obj);
        }

        public override int GetHashCode()
        {
            // Oddiy va barqaror hash: X va Z ni bitta butun songa birlashtiramiz.
            unchecked
            {
                return (X * 397) ^ Z;
            }
        }

        public override string ToString()
        {
            return "(" + X + ", " + Z + ")";
        }

        public static bool operator ==(GridPosition left, GridPosition right)
        {
            return left.Equals(right);
        }

        public static bool operator !=(GridPosition left, GridPosition right)
        {
            return !left.Equals(right);
        }
    }

    /// <summary>
    /// Dunyo maydonini (metr) chunk to'riga aylantiradigan yordamchi sinf.
    /// Barcha koordinatalar worldRoot ning mahalliy fazosida (local space) hisoblanadi.
    /// Dunyo markazi (0, 0) da joylashgan: 3000 m xarita -> [-1500, +1500].
    /// </summary>
    public sealed class WorldGrid
    {
        /// <summary>Dunyo tomonining uzunligi (metr).</summary>
        public float WorldSize { get; private set; }

        /// <summary>Bitta chunk tomonining uzunligi (metr).</summary>
        public float ChunkSize { get; private set; }

        /// <summary>X o'qidagi chunklar soni.</summary>
        public int Width { get; private set; }

        /// <summary>Z o'qidagi chunklar soni.</summary>
        public int Height { get; private set; }

        /// <summary>Jami chunklar soni (6 x 6 = 36).</summary>
        public int ChunkCount
        {
            get { return Width * Height; }
        }

        /// <summary>Birinchi chunk (0, 0) ning mahalliy burchagi.</summary>
        public Vector3 Origin { get; private set; }

        /// <summary>Dunyo markazi (mahalliy koordinata).</summary>
        public Vector3 Center { get; private set; }

        public WorldGrid(float worldSizeMeters, float chunkSizeMeters)
        {
            if (worldSizeMeters <= 0f)
            {
                throw new ArgumentOutOfRangeException("worldSizeMeters", "Dunyo o'lchami noldan katta bo'lishi kerak.");
            }

            if (chunkSizeMeters <= 0f)
            {
                throw new ArgumentOutOfRangeException("chunkSizeMeters", "Chunk o'lchami noldan katta bo'lishi kerak.");
            }

            WorldSize = worldSizeMeters;
            ChunkSize = chunkSizeMeters;

            // To'liq qamrov uchun yuqoriga yaxlitlaymiz. 3000 / 500 = 6.
            Width = Mathf.Max(1, Mathf.CeilToInt(worldSizeMeters / chunkSizeMeters));
            Height = Width;
            Origin = new Vector3(-worldSizeMeters * 0.5f, 0f, -worldSizeMeters * 0.5f);
            Center = Vector3.zero;
        }

        /// <summary>Koordinata dunyo to'ri ichidami?</summary>
        public bool IsInside(GridPosition position)
        {
            return position.X >= 0 && position.X < Width && position.Z >= 0 && position.Z < Height;
        }

        /// <summary>Chunk indeksini massivdagi o'rniga aylantiradi. Koordinata ichida bo'lishi shart.</summary>
        public int ToIndex(GridPosition position)
        {
            return position.Z * Width + position.X;
        }

        /// <summary>Massiv indeksidan chunk koordinatasini qaytaradi.</summary>
        public GridPosition FromIndex(int index)
        {
            int x = index % Width;
            int z = index / Width;
            return new GridPosition(x, z);
        }

        /// <summary>Chunkning mahalliy burchak koordinatasi (pivot).</summary>
        public Vector3 GetChunkOrigin(GridPosition position)
        {
            return new Vector3(
                Origin.x + position.X * ChunkSize,
                0f,
                Origin.z + position.Z * ChunkSize);
        }

        /// <summary>Chunkning mahalliy markazi.</summary>
        public Vector3 GetChunkCenter(GridPosition position)
        {
            Vector3 origin = GetChunkOrigin(position);
            return new Vector3(origin.x + ChunkSize * 0.5f, 0f, origin.z + ChunkSize * 0.5f);
        }

        /// <summary>
        /// Mahalliy dunyo koordinatasini chunk koordinatasiga aylantiradi.
        /// Natija to'r tashqarisida bo'lishi mumkin; kerak bo'lsa Clamp ishlatilsin.
        /// </summary>
        public GridPosition WorldToChunk(Vector3 localPosition)
        {
            int x = Mathf.FloorToInt((localPosition.x - Origin.x) / ChunkSize);
            int z = Mathf.FloorToInt((localPosition.z - Origin.z) / ChunkSize);
            return new GridPosition(x, z);
        }

        /// <summary>Koordinatani to'r chegarasiga qisadi.</summary>
        public GridPosition Clamp(GridPosition position)
        {
            return new GridPosition(
                Mathf.Clamp(position.X, 0, Width - 1),
                Mathf.Clamp(position.Z, 0, Height - 1));
        }

        /// <summary>Ikki chunk orasidagi qadamlar soni (Chebyshev masofasi).</summary>
        public int ChebyshevDistance(GridPosition a, GridPosition b)
        {
            return Mathf.Max(Mathf.Abs(a.X - b.X), Mathf.Abs(a.Z - b.Z));
        }
    }
}
