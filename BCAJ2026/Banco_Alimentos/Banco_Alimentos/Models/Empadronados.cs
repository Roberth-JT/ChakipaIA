namespace Banco_Alimentos.Models
{
    public class Empadronados
    {
        public int Id_Empadronado { get; set; }
        public string nombre_Empadro { get; set; }
        public string apellido_Empadro { get; set; }
        public string DNI_Empadro { get; set; }
        public int cantiperso_Empadro { get; set; }
        public DateTime? fechaNaci_Empadro { get; set; }
        public DateTime fechaemp_Empadro { get; set; }

        public virtual ICollection<Entregas> Entregas { get; set; } = new List<Entregas>();
    }
}
