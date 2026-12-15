using SupportAssistant.Application.Models.RequestModels;

namespace SupportAssistant.Application.Services;

/// <summary>
/// Example help-center articles for "Brightcart", a made-up online store.
/// Added by POST api/articles/samples (the "Add sample articles" button), so you can try the bot quickly.
/// </summary>
public static class SampleArticles
{
    public static readonly List<SaveArticleVM> All =
    [
        new()
        {
            Category = "Shipping",
            Title = "Shipping times and costs",
            Content =
                """
                We ship to all countries in the GCC. Orders placed before 2 pm (Dubai time) on a working day leave our warehouse the same day.
                Standard delivery takes 2 to 4 working days and costs 15 AED. Express delivery takes 1 working day inside the UAE and costs 35 AED.
                Standard delivery is free for orders over 200 AED. We do not deliver on public holidays.
                """,
        },
        new()
        {
            Category = "Shipping",
            Title = "How to track my order",
            Content =
                """
                When your order leaves the warehouse we send an email and an SMS with a tracking number.
                You can also open My Account > Orders and click "Track" next to the order.
                Tracking can take up to 12 hours to show the first update. If there is no update after 3 working days, contact support so we can check with the courier.
                """,
        },
        new()
        {
            Category = "Returns",
            Title = "Return policy",
            Content =
                """
                You can return most items within 14 days of delivery if they are unused and in the original box.
                Underwear, earphones, gift cards and personalized items cannot be returned for hygiene or legal reasons.
                Returns are free when the item is faulty or we sent the wrong item. For other returns, a 10 AED pickup fee is taken from the refund.
                """,
        },
        new()
        {
            Category = "Returns",
            Title = "How to start a return",
            Content =
                """
                1. Go to My Account > Orders and choose the order.
                2. Click "Return item", pick the item and the reason.
                3. Choose a pickup date. A courier collects the item from your address; please have it packed in the original box.
                You will get an email with the return number. Keep it until the refund arrives.
                """,
        },
        new()
        {
            Category = "Payments",
            Title = "Refund times",
            Content =
                """
                After the returned item reaches our warehouse we check it within 2 working days.
                Refunds to a card take 5 to 10 working days to appear, depending on your bank. Refunds to Brightcart Wallet are instant after the check.
                Cash-on-delivery orders are refunded to Brightcart Wallet or by bank transfer (IBAN needed).
                """,
        },
        new()
        {
            Category = "Payments",
            Title = "Payment methods",
            Content =
                """
                We accept Visa, Mastercard, American Express, Apple Pay, Brightcart Wallet and cash on delivery.
                Cash on delivery is available for orders up to 2,000 AED and has a 10 AED fee.
                You can split payments over 4 months with Tabby on orders between 100 and 5,000 AED.
                """,
        },
        new()
        {
            Category = "Account",
            Title = "Reset my password",
            Content =
                """
                On the sign-in page click "Forgot password?" and enter your email. We send a reset link that works for 30 minutes.
                If the email does not arrive, check your spam folder and make sure you used the email of your account.
                For security, our support team can never see or tell you your password.
                """,
        },
        new()
        {
            Category = "Orders",
            Title = "Change or cancel an order",
            Content =
                """
                You can cancel an order yourself in My Account > Orders while its status is "Processing".
                Once the status is "Shipped" it can no longer be cancelled; you can return it after delivery instead.
                The delivery address cannot be changed online after ordering. Please contact a support agent quickly and we will try to update it before shipping.
                """,
        },
    ];
}
