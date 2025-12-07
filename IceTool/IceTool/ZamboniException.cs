using System;
using System.Runtime.Serialization; // Diperlukan untuk konstruktor SerializationInfo

// HAPUS BARIS INI: namespace Zamboni;

// Ubah internal menjadi public agar bisa diakses oleh kelas lain di Global Namespace
public class ZamboniException : Exception
{
    // Konstruktor ini kemungkinan salah, karena memanggil konstruktor default 'Exception'
    // Coba ubah agar memanggil konstruktor base yang menerima inner exception
    public ZamboniException(Exception e)
        : base("An internal Zamboni error occurred.", e)
    {
    }

    public ZamboniException(string message)
        : base(message)
    {
    }

    public ZamboniException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    // Konstruktor yang diperlukan untuk deserialisasi/serialization (biasanya hanya perlu saat aplikasi berjalan di beberapa domain)
    protected ZamboniException(SerializationInfo info, StreamingContext context)
        : base(info, context)
    {
    }
}