namespace Rampart.Web.Lab;

// State left behind by a hands-on trial that must be cleared before the next trial.
// Examples from chapter 3: the sign-in attempt counter (a locked name would stay
// locked) and deactivated users (Lumen Optics could no longer sign in).
// "Start the trial" and "I did the trial" call ResetAsync on all the registered ones.
public interface ILabStateReset
{
    Task ResetAsync();
}
