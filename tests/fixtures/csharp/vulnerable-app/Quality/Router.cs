namespace VulnerableApp.Quality;

public static class Router
{
    // Cyclomatic complexity 17 (a path for each of the sixteen cases), above the default maximum of 15.
    public static string Controller(string path)
    {
        switch (path)
        {
            case "/home": return "Home";
            case "/about": return "About";
            case "/contact": return "Contact";
            case "/orders": return "Orders";
            case "/orders/new": return "NewOrder";
            case "/orders/edit": return "EditOrder";
            case "/customers": return "Customers";
            case "/customers/new": return "NewCustomer";
            case "/products": return "Products";
            case "/products/new": return "NewProduct";
            case "/reports": return "Reports";
            case "/settings": return "Settings";
            case "/users": return "Users";
            case "/users/new": return "NewUser";
            case "/help": return "Help";
            case "/status": return "Status";
            default: return "NotFound";
        }
    }

    // Safe: five paths.
    public static string Method(string verb) => verb switch
    {
        "GET" => "Read",
        "POST" => "Create",
        "PUT" => "Update",
        "DELETE" => "Remove",
        _ => "Unsupported",
    };

    // Nested ternary: chained ?: inside ?: (complexity 3, well below 15).
    public static string Tier(int score, bool vip) =>
        vip ? "Platinum" : score >= 100 ? "Gold" : "Standard";

    // Safe: a single ternary.
    public static string Label(bool active) => active ? "Active" : "Inactive";
}
