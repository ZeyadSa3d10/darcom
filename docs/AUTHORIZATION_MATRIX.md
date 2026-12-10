# Darcom authorization matrix

Authorization is enforced by the API. The JWT signature, issuer, audience, and expiration are validated first. For each authenticated request, the API loads the account's active state and current Identity role assignments from the database. It replaces role and RoleId claims from the token before ASP.NET Core authorization runs. A role change or account deactivation therefore affects the next request, without waiting for access-token expiry.

| Role | Allowed actions | Restricted actions | Endpoint examples | Ownership |
| --- | --- | --- | --- | --- |
| Anonymous | Browse published properties, submit public inquiries and requirements | Customer data and management actions | `GET /api/properties`, `POST /api/inquiries`, `POST /api/requirements` | Public data only |
| Buyer | Manage favorites; view own bookings, purchases, requirements, listing requests; update own profile; submit listing requests | Admin actions and other users' data | `api/favorites`, `api/booking-requests`, `api/purchase-requests`, `api/property-listing-requests/my`, `api/users/me` | User ID comes from the validated principal |
| Seller | Buyer actions plus submit and view own property listings | Admin actions and another user's properties | `api/seller/properties`, `POST /api/properties` | Property owner ID checked by the service |
| Agent | Submit property listings and view own submissions; management remains subject to service ownership checks | Admin-only review, user/role management, private owner information | `POST /api/properties`, `api/seller/properties/my` | Creator/owner association checked where implemented |
| Admin | Admin dashboard, property review and management, private owner information, user and role management | Cannot change their own role through the role-management action | `api/admin/*`, `api/properties/{id}`, admin-only media routes | Admin role comes from current database assignments |

The `Broker` Identity role and related legacy records remain in the existing schema; this work does not seed or recreate them. The current API has no broker controller. No separate permission system has been added beyond ASP.NET Core Identity roles.

Public property detail routes remain available, while anonymous property visibility and private owner data are limited by the property service. Customer routes derive the acting user's ID from validated token claims and scope data access to that ID; request DTOs do not authorize the caller.
