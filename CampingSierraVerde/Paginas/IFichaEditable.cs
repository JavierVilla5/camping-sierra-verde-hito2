namespace CampingSierraVerde.Paginas
{
    /// <summary>
    /// Página con una ficha que se puede estar editando (Monitores, Actividades y Alojamientos).
    /// La ventana principal la usa al salir para no perder cambios sin avisar (RF-03, boceto 09):
    /// pregunta «Volver / Descartar / Guardar» y actúa sobre la página.
    /// </summary>
    public interface IFichaEditable
    {
        /// <summary>Descripción de lo que se está editando («la ficha de Ana Torres Beltrán»); null si no hay nada.</summary>
        string FichaEnEdicion { get; }

        /// <summary>Intenta guardar la ficha; devuelve false si hay errores y no se ha guardado.</summary>
        bool GuardarFicha();

        /// <summary>Descarta los cambios de la ficha y vuelve a la consulta.</summary>
        void DescartarFicha();
    }
}
