Imports System.Globalization
Imports System.IO
Imports System.Net
Imports Newtonsoft.Json

''' <summary>
''' Consulta del valor del dólar (CMF), copiada de MarketONE (Objetos\ClienteREST.vb y Objetos\Dolar.vb).
''' La usa el envío de Facturas de Exportación en dólares, igual que Control DTE Emitidos al abrir.
''' </summary>
Public Class ClienteREST

    Private Const SERIE_DOLAR As String = "F073.TCO.PRE.Z.D"

    Private Const CMF_APIKEY As String = "9345d5bff36b42f0b4b1c942b6de2a97bb72d1b8"
    Private Const BCCH_USER As String = "pedro@wikets.cl"   ' usuario registrado en si3.bcentral.cl
    Private Const BCCH_PASS As String = "Earendil9"
    Public Shared Function ObtenerDolar(Optional ByVal fecha As Date? = Nothing) As Decimal
        ' Forzar TLS 1.2 (clave en .NET Framework 4.x)
        ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or CType(3072, SecurityProtocolType)

        Dim valor = ObtenerDolarBCCh(fecha)
        Return valor
    End Function

    ' API Banco Central 
    ' Parametros: Sin Fecha: devuelve el último valor disponible (últimos 10 días).  Si se ingresa la fecha, devuelve el último valor disponible hasta esa fecha (últimos 10 días).
    Public Shared Function ObtenerDolarBCCh(Optional ByVal fecha As Date? = Nothing) As Decimal
        Try
            ServicePointManager.SecurityProtocol = ServicePointManager.SecurityProtocol Or CType(3072, SecurityProtocolType)

            Dim hasta As Date = If(fecha.HasValue, fecha.Value.Date, Date.Today)
            Dim desde As Date = hasta.AddDays(-10)

            Dim url = "https://si3.bcentral.cl/SieteRestWS/SieteRestWS.ashx" &
                  "?user=" & Uri.EscapeDataString(BCCH_USER) &
                  "&pass=" & Uri.EscapeDataString(BCCH_PASS) &
                  "&function=GetSeries&timeseries=" & SERIE_DOLAR &
                  "&firstdate=" & desde.ToString("yyyy-MM-dd") &
                  "&lastdate=" & hasta.ToString("yyyy-MM-dd")

            Dim r = ConectarREST_GET(url)
            If r.Item1 <> 200 Then Return 0

            Dim res = JsonConvert.DeserializeObject(Of RespuestaBCCh)(r.Item3)
            If res Is Nothing OrElse res.Codigo <> 0 OrElse res.Series?.Obs Is Nothing Then Return 0

            ' Último valor válido con fecha <= hasta ("dd-MM-yyyy")
            Dim ultimo = res.Series.Obs.
            Where(Function(o) o.statusCode = "OK" AndAlso
                  Date.ParseExact(o.indexDateString, "dd-MM-yyyy", CultureInfo.InvariantCulture) <= hasta).
            LastOrDefault()

            If ultimo Is Nothing Then Return 0
            Return Decimal.Parse(ultimo.value, CultureInfo.InvariantCulture)
        Catch ex As Exception
            Debug.WriteLine("BCCh excepción: " & ex.Message)
            Return 0
        End Try
    End Function

    Public Shared Function ConectarREST_GET(ByVal wURL As String) As Tuple(Of Integer, String, String)
        Dim wStatus As Integer = 0
        Dim wStatusDesc = ""
        Dim wResponse = ""
        Try
            Dim wReq = CType(WebRequest.Create(wURL), HttpWebRequest)
            wReq.Method = "GET"
            wReq.Accept = "application/json"
            wReq.Timeout = 15000
            Using wResp = CType(wReq.GetResponse(), HttpWebResponse)
                wStatus = CInt(wResp.StatusCode)
                wStatusDesc = wResp.StatusDescription
                Using sr As New StreamReader(wResp.GetResponseStream())
                    wResponse = sr.ReadToEnd()
                End Using
            End Using
        Catch wex As WebException
            Dim resp = TryCast(wex.Response, HttpWebResponse)
            If resp IsNot Nothing Then
                wStatus = CInt(resp.StatusCode)
                wStatusDesc = resp.StatusDescription
                Using sr As New StreamReader(resp.GetResponseStream())
                    wResponse = sr.ReadToEnd()   ' cuerpo del error (ej: apikey inválida)
                End Using
            Else
                wStatusDesc = wex.Status.ToString() & ": " & wex.Message   ' ej: SecureChannelFailure = TLS
            End If
        Catch ex As Exception
            wStatusDesc = ex.Message
        End Try
        Return Tuple.Create(wStatus, wStatusDesc, wResponse)
    End Function

End Class


'Public Shared Function ObtenerDolar() As Decimal
'    Try
'        Dim Token = "$2a$10$sVphRoBk3yg9SIP9bF7yLOQKPJDjHWUSHs9VAmD40Rsx2HpI8MY9O" 'Tiken Válido para Wikets Software hasta Nov-2027
'        Dim URL = "https://api.cmfchile.cl/api-sbifv3/recursos_api/dolar?apikey=9345d5bff36b42f0b4b1c942b6de2a97bb72d1b8&formato=json"
'        Dim respuesta = ConectarREST_GET(URL)
'        If respuesta.Item1 = 200 Then
'            Dim resultado = JsonConvert.DeserializeObject(Of ResultadoDolar)(respuesta.Item3)
'            If resultado IsNot Nothing Then
'                Return resultado.Dolares.FirstOrDefault().Valor.Replace(".", "").Replace(".", "").ToDecimal(3)
'            End If
'        End If
'        Return 0
'    Catch ex As Exception
'        Return 0
'    End Try
'End Function

'Public Shared Function ConectarREST_GET(ByVal wURL As String) As Tuple(Of Integer, String, String)

'    Dim wReq = WebRequest.Create(wURL)
'    wReq.Method = "GET"
'    wReq.ContentType = "application/json; charset=utf-8"
'    wReq.ContentLength = 0
'    Dim wStatus As HttpStatusCode = HttpStatusCode.Unused
'    Dim wStatusDesc = ""
'    Dim wResponse = ""

'    Try
'        Dim wResp = CType(wReq.GetResponse(), HttpWebResponse)
'        wStatus = wResp.StatusCode
'        wStatusDesc = wResp.StatusDescription
'        Dim StreamReader = New StreamReader(wResp.GetResponseStream())
'        wResponse = StreamReader.ReadToEnd()
'    Catch wex As WebException

'        If wex.Message.Contains("403") Then
'            wStatus = HttpStatusCode.Forbidden
'            wStatusDesc = wStatus.ToString()
'        End If

'    Catch ex As Exception
'        wStatus = 0
'        wStatusDesc = ex.Message
'    End Try

'    Return New Tuple(Of Integer, String, String)(Convert.ToInt32(wStatus), wStatusDesc, wResponse)

'End Function


'Public Class ResultadoDolar
'    Public Property Dolares As List(Of DetalleDolar)
'End Class

'Public Class DetalleDolar
'    Public Property Valor As String
'    Public Property Fecha As String
'End Class


' ---- Modelos Banco Central ----
Public Class RespuestaBCCh
    Public Property Codigo As Integer
    Public Property Descripcion As String
    Public Property Series As SerieBCCh
End Class
Public Class SerieBCCh
    Public Property seriesId As String
    Public Property descripEsp As String
    Public Property Obs As List(Of ObsBCCh)
End Class
Public Class ObsBCCh
    Public Property indexDateString As String
    Public Property value As String
    Public Property statusCode As String
End Class

