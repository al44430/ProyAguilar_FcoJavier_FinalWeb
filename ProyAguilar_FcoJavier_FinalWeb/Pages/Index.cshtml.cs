using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Data.SqlClient;

namespace ProyAguilar_FcoJavier_FinalWeb.Pages
{
    public class IndexModel : PageModel
    {
        private readonly string _connectionString = "Server=localhost\\SQLEXPRESS01;Database=TiendaMagicaDB;Trusted_Connection=True;TrustServerCertificate=True;";

        private static readonly Dictionary<string, string> TablasPermitidas = new()
        {
            { "Pociones", "Pociones" },
            { "Amuletos", "Amuletos" },
            { "Pergaminos", "Pergaminos" },
            { "Piedras Mágicas", "PiedrasMagicas" }
        };

        public IndexModel()
        {
        }

        public class ArticuloMagico
        {
            public string SKU { get; set; } = string.Empty;
            public string Nombre { get; set; } = string.Empty;
            public decimal Precio { get; set; }
            public int Existencia { get; set; }
        }

        [BindProperty]
        public string Nombre { get; set; } = string.Empty;

        [BindProperty]
        public string Categoria { get; set; } = string.Empty;

        [BindProperty]
        public string PrecioTexto { get; set; } = string.Empty;

        [BindProperty]
        public string ExistenciaTexto { get; set; } = string.Empty;

        [TempData]
        public string? MensajeSistema { get; set; }

        [TempData]
        public bool EsError { get; set; }

        public List<ArticuloMagico> ListaPociones { get; set; } = new();
        public List<ArticuloMagico> ListaAmuletos { get; set; } = new();
        public List<ArticuloMagico> ListaPergaminos { get; set; } = new();
        public List<ArticuloMagico> ListaPiedras { get; set; } = new();

        public void OnGet()
        {
            CargarInventario();
        }

        public IActionResult OnPost()
        {
            if (string.IsNullOrWhiteSpace(Nombre) || string.IsNullOrWhiteSpace(Categoria))
            {
                EsError = true;
                MensajeSistema = "Error: El nombre del artículo y la categoría son obligatorios.";
                CargarInventario();
                return Page();
            }

            if (!TablasPermitidas.TryGetValue(Categoria, out string? tablaDestino))
            {
                EsError = true;
                MensajeSistema = "Error: Categoría no válida.";
                CargarInventario();
                return Page();
            }

            string precioNormalizado = (PrecioTexto ?? string.Empty).Replace(',', '.');
            if (!decimal.TryParse(precioNormalizado, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal precio) || precio < 0 ||
                !int.TryParse(ExistenciaTexto, out int existencia) || existencia < 0)
            {
                EsError = true;
                MensajeSistema = "Error: Precio y existencia deben ser números válidos mayores o iguales a cero.";
                CargarInventario();
                return Page();
            }

            try
            {
                string skuAsignado = string.Empty;

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string sqlInsert = $@"
                        INSERT INTO {tablaDestino} (Nombre, Precio, Existencia)
                        OUTPUT inserted.SKU
                        VALUES (@Nombre, @Precio, @Existencia);";

                    using (SqlCommand cmd = new SqlCommand(sqlInsert, conn))
                    {
                        cmd.Parameters.AddWithValue("@Nombre", Nombre.Trim());
                        cmd.Parameters.AddWithValue("@Precio", precio);
                        cmd.Parameters.AddWithValue("@Existencia", existencia);

                        object? resultado = cmd.ExecuteScalar();
                        skuAsignado = resultado?.ToString() ?? string.Empty;
                    }
                }

                EsError = false;
                MensajeSistema = $"Artículo '{Nombre.Trim()}' registrado correctamente con SKU: {skuAsignado}";
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                EsError = true;
                MensajeSistema = $"Error al guardar en SQL Server: {ex.Message}";
                CargarInventario();
                return Page();
            }
        }

        private void CargarInventario()
        {
            try
            {
                ListaPociones = ConsultarTabla("Pociones");
                ListaAmuletos = ConsultarTabla("Amuletos");
                ListaPergaminos = ConsultarTabla("Pergaminos");
                ListaPiedras = ConsultarTabla("PiedrasMagicas");
            }
            catch (Exception ex)
            {
                EsError = true;
                MensajeSistema = $"No se pudo cargar el inventario desde SQL Server: {ex.Message}";
            }
        }

        private List<ArticuloMagico> ConsultarTabla(string nombreTabla)
        {
            var lista = new List<ArticuloMagico>();

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = $"SELECT SKU, Nombre, Precio, Existencia FROM {nombreTabla} ORDER BY Id;";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                using (SqlDataReader reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        lista.Add(new ArticuloMagico
                        {
                            SKU = reader.GetString(0),
                            Nombre = reader.GetString(1),
                            Precio = reader.GetDecimal(2),
                            Existencia = reader.GetInt32(3)
                        });
                    }
                }
            }

            return lista;
        }
    }
}