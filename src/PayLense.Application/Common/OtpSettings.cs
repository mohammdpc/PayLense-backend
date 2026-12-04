namespace PayLense.Application.Common;


public class OtpSettings
{

    public string Sender { get; set; } = "Smtp";

    
    public bool RequirePhoneVerification { get; set; }
}
