using Microsoft.EntityFrameworkCore.Metadata.Conventions;

namespace Banco_Alimentos.Models
{
    public class Categorias
    {
        public int ID_Categoria { get; set; }

        public string Nombre_Categoria { get; set; }
        public ICollection<Alimento>? Alimentos { get; set; }
    }
}
