using System;

public enum Kind { Ball, Fish, Box }

// Something the user puts out for the cats. X, Y is where it touches the ground.
public class Thing
{
    public readonly Kind Kind;
    public double X, Y, VX, VY, Angle, Age, Eaten, Fade;
    public bool Held;
    public Brain User; // the cat that is eating it or sits in it
    public Thing(Kind kind) { Kind = kind; }

    public bool Free { get { return !Held && User == null && Eaten < 1; } }
    public bool Gone { get { return Fade > 5; } }
    double HalfWidth { get { return (Kind == Kind.Ball ? Toys.BallRadius : Kind == Kind.Fish ? 24 : 52) * Brain.Size; } }

    public void Update(double dt, World w)
    {
        Age += dt;
        if (Eaten >= 1) Fade += dt;
        if (Held) return;
        double before = Y, r = HalfWidth, x = X + VX * dt;
        X = w.Keep(x, X, Y, r);
        if (X != x) VX *= -.7;
        Y += VY * dt + Brain.G * dt * dt / 2;
        VY += Brain.G * dt;
        double land = w.Landing(X, before);
        if (Y >= land)
        {
            Y = land;
            VY = VY > 140 ? -VY * (Kind == Kind.Ball ? .52 : Kind == Kind.Fish ? .3 : .15) : 0;
            VX *= Math.Exp(-(Kind == Kind.Ball ? .8 : 7) * dt); // wool rolls, the rest slides to a stop
            if (Math.Abs(VX) < 4) VX = 0;
        }
        if (Kind == Kind.Ball) Angle += VX * dt / r * 57.3;
    }
}
