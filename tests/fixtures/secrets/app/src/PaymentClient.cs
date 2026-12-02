namespace Shop;

public sealed class PaymentClient
{
    private const string ApiKey = "{{stripe-secret-key}}";

    // Revoked token kept for a regression test.
    private const string SlackBot = "{{slack-token}}"; // lydius:allow
}
