using sistema_gestion_cafetera.Core.Entities;

namespace sistema_gestion_cafetera.Core.Interfaces
{
    public interface IUsuarioRepository
    {
        Task<IEnumerable<Usuario>> GetAllAsync();

        Task<Usuario?> GetByIdAsync(int idUsuario);

        Task<bool> ExistsAsync(int idUsuario);

        Task<Usuario> AddAsync(Usuario usuario);

        Task UpdateAsync(Usuario usuario);
    }
}
