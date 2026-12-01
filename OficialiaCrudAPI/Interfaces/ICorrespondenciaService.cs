using OficialiaCrudAPI.DTO;
using OficialiaCrudAPI.Models;

namespace OficialiaCrudAPI.Interfaces
{
    public interface ICorrespondenciaService
    {
        Task<List<CorrespondenciaDto>> ObtenerCorrespondencias(string userId);
        Task<bool> RegistrarCorrespondencia(CorrespondenciaDto correspondenciaDto, string creadorId, string creadorNombre, string? creadorArea);
        Task<bool> EliminarCorrespondencia(int id);
        Task<bool> EditarCorrespondencia(CorrespondenciaDto correspondenciaDto);
        Task<int> ObtenerNuevasCorrespondencias(DateTime ultimaFecha);
        Task<List<CorrespondenciaDto>> ObtenerTodasLasCorrespondencias();
        Task<bool> ActualizarEstadoCorrespondencia(int id, int nuevoStatus);
        Task<List<FormularioAreaDestinoDto>> ObtenerAsignaciones();


    }
}
