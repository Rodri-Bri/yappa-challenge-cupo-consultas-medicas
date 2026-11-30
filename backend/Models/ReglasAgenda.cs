namespace ConsultasPlan.Models;

public sealed record ReglasAgenda(int HorasMinimasCancelacion)
{
    public TimeSpan AnticipacionMinimaCancelacion => TimeSpan.FromHours(HorasMinimasCancelacion);
}
