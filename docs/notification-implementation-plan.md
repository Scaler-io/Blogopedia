# Notification implementation plan

This tracker sits beside [`blogopedia-build-plan.md`](blogopedia-build-plan.md). The build plan stays the architecture and contract source. This file records notification slices, what is done, and what is deferred.

## Rules

- Notification Service stays at `src/backend/services/notification-service`.
- Identity Server publishes email events. It does not send SMTP and does not open Azurite.
- Notification Service owns Azure Table history, Azure Blob HTML templates, placeholder rendering, Mailtrap delivery, and retry.
- Notification Service follows the reserved domain-service folders: interfaces in `Application/Abstractions`, processors in `Application/Services`, entities in `Domain/Entities`, stores in `Infrastructure/Persistence`, and consumers in `Infrastructure/Messaging`.
- Notification Dispatcher Worker stays unwired until the Mongo inbox slice.
- Browser clients still call Gateway only. Reserved `/api/v1/notifications/**` inbox routes stay unimplemented in this slice.
- Shared logging comes from `Blogopedia.Hosting` and `Blogopedia.Observability`. Application logs use `Here()`, `MethodEntered()`, and `MethodExited()`.

## Status

| Slice | Status |
|---|---|
| Identity email: RabbitMQ events, Azurite history and templates, Mailtrap, durable retry | Done |
| In-app Mongo inbox and dispatcher fan-out | Pending |
| Editorial and comment email | Pending |
| User-tenant confirmation, reset, 2FA, and security email | Done |

## Identity email slice

Deliver:

- MassTransit RabbitMQ publishing from Identity Server for `AdminTwoFactorCodeIssued` and `AdminPasswordResetRequested`
- Notification Service consumers that write `NotificationHistory` rows before acknowledging the broker
- HTML templates in blob container `notification-templates` with `[placeholder]` tokens, Blogopedia green styling, Titillium Web, and inline unDraw illustrations
- Pluggable `IEmailSender` with Mailtrap SMTP settings in configuration. Local compose sends to Mailtrap Local on `mailtrap-local:3535` with no SMTP auth
- Retry of `Pending` and `Failed` rows, then `Dead` after max attempts
- Development Identity Server logs of reset URLs as a local fallback. Security codes stay out of logs and are read from Mailtrap
- User-tenant confirmation, password-reset, optional 2FA, Account Center security codes, and security-change notices (`UserEmailConfirmationRequested`, `UserPasswordResetRequested`, `UserTwoFactorCodeIssued`, `UserSecurityCodeIssued`, `UserAccountSecurityChanged`)

## Deferred

- Mongo `notification_db` inbox APIs
- Notification Dispatcher recipient fan-out
- Product email for posts, comments, and settings
- Production Azure Storage accounts in place of Azurite
