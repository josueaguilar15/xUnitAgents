using SupportAgent.Evals.Contracts;

namespace SupportAgent.Evals.Implementation;

public sealed class SupportToolRegistry
{
    public const string GetOrderStatusTool = "GetOrderStatus";
    public const string GetRefundPolicyTool = "GetRefundPolicy";
    public const string GetInvoiceDetailsTool = "GetInvoiceDetails";
    public const string CheckAccountSubscriptionTool = "CheckAccountSubscription";
    public const string CreateSupportTicketTool = "CreateSupportTicket";

    private readonly Dictionary<string, string> _orders = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ORD-1042"] = "Pedido ORD-1042 | Estado: En tránsito | Transportista: AeroExpress | Entrega estimada: 18 de diciembre de 2026",
        ["ORD-2099"] = "Pedido ORD-2099 | Estado: Entregado | Transportista: LogiFast | Entregado el: 12 de diciembre de 2026"
    };

    private readonly Dictionary<string, string> _invoices = new(StringComparer.OrdinalIgnoreCase)
    {
        ["INV-8821"] = "Factura INV-8821 | Estado: Pagada | Monto total: $149.00 USD | Fecha de emisión: 10 de diciembre de 2026"
    };

    public ToolOutput Execute(string toolName, string arguments)
    {
        var content = toolName switch
        {
            GetOrderStatusTool => _orders.TryGetValue(arguments, out var order)
                ? order
                : $"Pedido {arguments} | Estado: No encontrado",

            GetRefundPolicyTool =>
                "Política de reembolsos | Plazo máximo de devolución: 30 días calendario desde la entrega | Método: reembolso al medio de pago original en 5 días hábiles",

            GetInvoiceDetailsTool => _invoices.TryGetValue(arguments, out var invoice)
                ? invoice
                : $"Factura {arguments} | Estado: No encontrada",

            CheckAccountSubscriptionTool =>
                "Cuenta verificada | Plan activo: Pro Anual | Estado: Activa | Próxima renovación: 15 de enero de 2027",

            CreateSupportTicketTool =>
                $"Ticket creado: TKT-5091 | Prioridad: Alta | SLA de primera respuesta: 4 horas | Motivo: {arguments}",

            _ => throw new InvalidOperationException($"Herramienta desconocida: {toolName}")
        };

        return new ToolOutput(toolName, arguments, content);
    }
}
