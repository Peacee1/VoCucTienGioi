using System;

// Only presents XP already confirmed by the server; never awards or predicts progress.
public sealed class MobileXpPresentation
{
    double baseline = -1;
    double pending;
    double observedAt;
    double window = 10;
    public void Observe(double total, double now)
    {
        if (double.IsNaN(total) || double.IsInfinity(total) || total < 0) return;
        if (baseline >= 0 && total >= baseline)
        {
            pending += total - baseline;
            window = Math.Max(2, Math.Min(30, now - observedAt));
        }
        else pending = 0;
        baseline = total;
        observedAt = now;
    }
    public double TakePulse(double seconds)
    {
        if (pending <= 0) return 0;
        double amount = window <= seconds ? pending : pending * seconds / window;
        pending = Math.Max(0, pending - amount);
        window = Math.Max(0, window - seconds);
        return amount;
    }
}
