using System;

namespace VisualWinda;

public sealed class Spring
{
	public double Value;

	public double Velocity;

	public double Target;

	public double Stiffness = 340.0;

	public double Damping = 27.0;

	public Spring(double v)
	{
		Value = (Target = v);
	}

	public bool Step(double dt)
	{
		double num = (0.0 - Stiffness) * (Value - Target) - Damping * Velocity;
		Velocity += num * dt;
		Value += Velocity * dt;
		if (Math.Abs(Value - Target) < 0.08 && Math.Abs(Velocity) < 0.6)
		{
			Value = Target;
			Velocity = 0.0;
			return false;
		}
		return true;
	}

	public void Snap(double v)
	{
		Value = (Target = v);
		Velocity = 0.0;
	}
}
