# NexusHub 
This document explains how login, signup, and password recovery work in this project, and the reasoning behind each design decision.

## How It All Fits Together
When someone signs up for the first time:

They provide their name, email, and password. The account is created immediately, but access is not granted right away: first, a 6-digit verification code is emailed to them. Once they enter that code correctly, the account is marked as verified and they are logged in automatically. 
If the code doesn't arrive in time (delayed delivery, spam filtering, etc.), they can request a new one rather than being permanently locked out.


When a returning user logs in:

They enter their email and password as usual.
Behind the scenes, the system checks: does this account exist, is it currently locked due to failed attempts,
is the password correct?, and has the email been verified. If all checks pass, a token is issued confirming they are logged in.


When a user forgets their password:

They submit their email, and if it belongs to a registered account,
a reset code is sent to it. The response is intentionally identical whether or 
not the email exists, so this endpoint cannot be used to determine which emails are registered in the system.
Once the user submits the code along with a new password, the password is updated and they are directed 
to log in again with their new credentials.






## What Each Endpoint Does

Register: `POST /api/Auth/register` Creates the account in an unverified state and sends a 6-digit verification code by email.

Verify Email: `POST /api/Auth/verify-email` Confirms the code the user submits. If it is correct and has not expired, the account is marked as verified and the user is logged in immediately as part of the same response.

Resend OTP:`POST /api/Auth/resend-otp` Issues a new verification code in case the original expired or was not received.

Login: `POST /api/Auth/login` Authenticates a verified, returning user. Checks the account exists, is not locked, has the correct password, and is verified before issuing a login token.

Forgot Password: `POST /api/Auth/forgot-password` Initiates password recovery by sending a reset code, without ever confirming or denying whether the submitted email is registered.

Reset Password: `POST /api/Auth/reset-password` Accepts the reset code and new password, updates the account, and requires the user to log in again with the new credentials.



## Key Design Decisions

Why login failures return a generic message: If the system distinguished between "wrong password" and "no account with that email," it would be possible to determine which emails are registered simply by observing the different responses. To prevent this, both cases return the same message: "Invalid email or password."

Why email verification logs the user in automatically, but password reset does not: Email verification occurs once, at account creation, and directly establishes the user's identity. Password reset is treated as a more sensitive action, so the user is required to log in again afterward rather than being automatically authenticated.

Why accounts lock after five failed login attempts: This is a standard safeguard against automated password-guessing (brute-force) attacks. After five consecutive failed attempts, the account is locked for 15 minutes before further attempts are allowed.