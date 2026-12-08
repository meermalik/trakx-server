# TrakX Web Portal – Requirements Document

Source: read-only walkthrough of https://www.trakxgps.com (public site + logged-in `/panel`, user role **manager**) on 2026-12-08, plus the Mobile API spec (`https://api.trakxgps.com/v3/api-docs/Mobile`, "Fleet Management API"). Nothing was created, edited or deleted during the walkthrough.

**Limits of this document.** The test account has the `manager` role. Most "Add New …" buttons were disabled for it, and list tables did not render rows for it (some calls returned 403). Create/edit forms, table columns, and the Profile and Update Password dialogs were therefore not observed. Those parts are marked **TBC** (to be confirmed) and need a super-admin or admin walkthrough or screenshots. The Dashboard shows static sample data (dates from May 2025, 1,217 vehicles), not live data.

---

## 1. Product overview

TrakX is a GPS fleet-tracking platform for Indian commercial vehicle owners. The platform has two parts:
1. A **public marketing site** that leads to login.
2. An authenticated **fleet-management portal** (`/panel/*`) for managers and admins.

The portal is built on Next.js with Radix/shadcn-style UI and OpenStreetMap tiles. It has a light/dark theme toggle.

## 2. Roles and access

| Item | Requirement |
|---|---|
| Authentication | Username and password, "Remember me" (default on), show/hide password. Unauthenticated `/panel/*` requests redirect to `/login?returnUrl=<path>`. |
| Roles | A `manager` role was observed. The portal has a Roles module, so roles are configurable (TBC). |
| Permissions | Create buttons are disabled when the role lacks permission. Role permissions must drive both the visible actions and API authorization (403). |
| Data scope | Several lists have a **View Mode** (observed value "My Data"). Other values are TBC, most likely including hierarchy or all data for admins. |
| Profile menu | Shows name, `@username`, role badge, and the items Profile, Update Password and Logout. |

## 3. Public site

- Hero: "India ka apna GPS Tracking App", a free live GPS demo (₹0, sub-10s tracking) and a link to `/login`.
- Sections: customer testimonials, Pan-India coverage cities (Delhi-NCR, Mohali, Gujarat, Punjab), About TrakX, FAQ (how to start live tracking, business benefits, multiple vehicles on one screen, cost), contact info, and a live-map preview.
- Anchors: `#track-card`, `#testimonials`, `#coverage`, `#contact-info`.
- The `/pricing`, `/features`, `/about` and `/contact` routes show a placeholder page and are not real content. They should be removed or built.

## 4. Login page (`/login`)

- Title "Sign In", subtitle "Enter credentials to access your fleet dashboard".
- Fields: Username and Password (with show/hide), plus a "Remember me" checkbox.
- Button: "Sign In to Dashboard". A "Back to Home" link and a "Protected by TrakX Telematics Security" footer.
- Backend: `POST /mobile/auth/login`. The refresh token flow and 1-hour access token are the same as in the app.
- A returnUrl redirect after login (TBC).

## 5. Portal shell

- **Top bar.** Sidebar toggle, logo, vehicle search (on the tracking page), Filters, Download fleet data, **Alerts** (with a count badge), theme toggle, and the user menu.
- **Sidebar sections:**
  - MAIN: Dashboard, Vehicle Tracking, Geofences.
  - FLEET MANAGEMENT: Roles, Users, Devices, Vehicles, Drivers.
  - BILLING: Subscription Plans, Subscription History, Credit History.
  - OPERATIONS: Integration Partner, Vehicle Assignments, Reports.
- Collapsible icon-only sidebar. Toast notifications (shortcut Alt+T).

## 6. Modules

### 6.1 Dashboard (`/panel/dashboard`)
- Filter bar: date range (default "Last 7 Days"), **Top N** (10), **Type** (All Data), and Apply.
- **Vehicle States**: counts of Moving, Idle, Stopped and Offline.
- **Model Analytics**: a donut of vehicles by device model (GT06N, GT02A, GV55, VT100, Other Models), with the total in the centre and a count per model in the legend.
- **Subscriptions Analytics**: a donut by plan (Premium, Standard, Basic, Trial), with the total in the centre and a count per plan in the legend.
- **Overview** cards: Total Users, Total Vehicles, Active Devices (with %), Expired Devices (with %).
- Bar charts, top N per vehicle: **Overspeeding** (event count), **Idle** (hours) and **Expire** (days to expiry).
- **Sales Analysis**: Total Revenue, Total Orders, Average Order Value, a daily **Revenue Flow** chart and a **Plan Revenue** split.
- Requirement: all widgets driven by real APIs and respecting the date range, Top N and Type filters. The current data is static and these APIs are not in the Mobile spec (TBC).

### 6.2 Vehicle Tracking (`/panel/vehicles/live`)
- Search by plate.
- Status filter chips with counts: All, Running, Idle, Stopped, No Signal.
- Left list, paginated ("N VEHICLES • PAGE x/y"). Each card shows:
  - Speed (Kmph), plate and last-updated time.
  - Battery %, signal quality and ignition ON/OFF.
  - Reverse-geocoded address.
  - An "Add Driver" shortcut to `/panel/drivers`.
- Map (OpenStreetMap): "View on Map (N)" and a marker per vehicle. Selecting a vehicle focuses the map (TBC).
- Real-time updates over SSE `GET /stream/telemetry/{vehicleId}` with an initial snapshot from `POST /mobile/vehicles/snapshot`. The map uses `POST /mobile/vehicles/live-map` (id, plate, lat, lng, heading, state, lastUpdatedAt).
- Per-vehicle detail, as in the mobile app: trips, trip history, share, navigation, parking alarm, engine lock/unlock, alert settings, mileage, GPS details and GPS certificate (see section 7).
- Filters and Download fleet data (export format TBC).

### 6.3 Geofences (`/panel/geofences`)
- Search, **Geofence Type** and **Location Type** filters, and an "Add New Geofence" button (permission-gated).
- Fields (API `GeofenceRequestDto`): name, geofenceType, locationType, geometry (circle: center and radius in metres, or polygon) and assigned vehicleIds.
- List fields: id, name, types, address, vehicleCount, active, createdAt, radius or polygon point count.
- Actions: view, edit, delete and enable/disable (`PATCH …/toggle-active`).
- Type lists come from `/mobile/types/geofence-types` and `/geofence-location-types`.

### 6.4 Roles (`/panel/roles`)
- "Roles Management: Manage roles and permissions". Search, and an "Add New Role" button.
- The permission model and columns were not observed (TBC). It is a prerequisite for hiding or disabling actions per role.

### 6.5 Users (`/panel/users`)
- "Manage system users and their permissions". Search, a **Role** filter and a **View Mode** filter (observed "My Data").
- "Add New User" (permission-gated). Create, edit, enable/disable, role assignment and reset password.
- The user hierarchy (admin, manager, end user) is TBC. Profile fields from the API are in section 7.

### 6.6 Devices (`/panel/devices`)
- "Manage GPS tracking devices". Search, View Mode and "Add New Device".
- Device fields known from the API: IMEI, SIM number, model, and tracking type or protocol. Provisioning and assignment rules are TBC.

### 6.7 Vehicles (`/panel/vehicles`)
- "Manage fleet vehicles and their assignments". Search and filters for **State**, **Protocol** and **View Mode**, plus "Add New Vehicle".
- Fields: licensePlate, deviceImei, simNumber, vehicleType, deviceModel, subscriptionStatus, planName, subscriptionExpiresOn, mileage and odometer.
- Summary: totalVehicles, activeVehicles, inactiveVehicles and nearestExpiry.

### 6.8 Drivers (`/panel/drivers`)
- "Manage fleet drivers, licenses and vehicle assignments". Search and "Add New Driver".
- Fields: fullName, phoneNumber, licenseNumber, licenseExpiryDate, licenseType, driverImageUrl (image upload via the Cloudinary signature endpoint), assignedVehiclePlate, createdAt and updatedAt.
- Actions: create, edit, assign to or unassign from a vehicle (`force` option to reassign) and delete (a hard delete exists in the API; consider soft delete in the portal).

### 6.9 Subscription Plans (`/panel/subscription-plans`)
- "Manage subscription plans for your platform". Search. Plans observed on the dashboard: Premium, Standard, Basic and Trial. Plan fields, pricing and durations are TBC.

### 6.10 Subscription History (`/panel/subscription-history`)
- "View subscription transaction history and payment records". Search and a **Plan** filter (All Plans). Read-only.

### 6.11 Credit History (`/panel/credit-history`)
- "View your credit transaction history and balance records". Search. Read-only ledger. Credits appear to be consumed when subscriptions are bought (TBC).

### 6.12 Integration Partner (`/panel/integration-partner`)
- "Manage integration partners and their details". Search. Fields are TBC.

### 6.13 Vehicle Assignments (`/panel/integration-partner-details`)
- "Manage vehicle assignments to integration partners". Search and "Add New Vehicle registration" (permission-gated).

### 6.14 Reports (`/panel/report`)
- Form: **Report Type**, **Vehicle**, **Time Period** (default Today) and **Generate**.
- Result area: columns, a summary, rows and pagination (`ReportResponse`). The empty state reads "No Report Generated".
- Report types:

| Type | Description |
|---|---|
| General Report | Overall activity, distance, speed and odometer summary. |
| Ignition Report | Ignition ON/OFF events with time and location. |
| Idle Report | Idle time with time and location. |
| Stoppage Report | Stoppage duration with time and location. |
| Overspeed Report | Overspeed events with distance and speed. |
| Geofence Entry/Exit Report | Geofence entry/exit events with time and location. |
| Trip Report | Trip timeline, distance, speed and fuel consumption. |

- API: `GET /mobile/types/report-types` and `POST /mobile/reports/{reportType}`. The body is `{vehicleId, timeRange, filters, page, sort}`, the response has typed, sortable columns and the result is paginated. Report export (CSV, PDF or Excel) is TBC.

### 6.15 Alerts (top-bar bell)
- Badge with the unread count and a list of events (TBC). Alert types: overspeed (limit in km/h), idle (threshold in minutes), stoppage (threshold in hours), geofence, ignition, external power, low battery and towing.
- Per-vehicle or bulk alert settings. Mute notifications for the current user.

### 6.16 Profile (`/panel/profile`) and Update Password
- **Header**: avatar initials, full name, `@username` and a role badge (MANAGER).
- **Fleet Overview**: Total Fleet, Active, Inactive and Nearest Expiry.
- **My Vehicles**: count ("N Total • N Shown") and a search by plate, IMEI or SIM. Each vehicle card shows:
  - Status (Active) and plate.
  - Vehicle type (TRUCK).
  - Device model and IMEI.
  - SIM number.
  - Plan name and expiry date.
- **Contact Details** (with an **Edit** button): Email, Phone and Organization.
- **Address Details**: Address Type (for example HOME), Street Line 1, City, State, Postal Code and Country.
- **Update Password**: opened from the user menu. The dialog fields were not opened (TBC). Mobile API: `GET/PATCH /mobile/users/profile`, `PATCH /mobile/users/reset-password`, `GET /mobile/users/subscriptions` and `/mobile/types/address-types`.

## 7. API mapping (Mobile API; web-specific APIs for admin modules are TBC)

| Area | Endpoints |
|---|---|
| Auth | `POST /mobile/auth/login`, `/refresh` (header `X-Refresh-Token`), `/logout` |
| Vehicles | `GET /mobile/vehicles/my`, `POST /mobile/vehicles/my-live`, `/live-map`, `/snapshot`; `GET /mobile/vehicles/{id}/trips`, `/gps-details`, `/alert-settings`; `PATCH …/parking-alarm`, `…/mileage`, `/alert-settings`; `POST …/gps-certificates/preview` |
| Commands | `PATCH /mobile/command/{vehicleId}/engine-lock` |
| Streaming | `GET /stream/telemetry/{vehicleId}` (SSE) |
| Drivers | `POST /mobile/drivers`, `/drivers/search`; `GET/PUT /mobile/drivers/{id}`; `DELETE …/hard`; `POST/DELETE /mobile/vehicles/{id}/driver` |
| Geofences | `GET/POST /mobile/geofences`; `GET/PUT/DELETE /mobile/geofences/{id}`; `PATCH …/toggle-active` |
| Reports | `GET /mobile/types/report-types`, `POST /mobile/reports/{reportType}` |
| Users | `GET/PATCH /mobile/users/profile`, `PATCH /mobile/users/reset-password`, `GET /mobile/users/subscriptions`, `GET/PATCH /mobile/users/notifications/mute` |
| Types | `/mobile/types/{report-types, geofence-types, geofence-location-types, alert-types, address-types}` |
| Misc | `/mobile/fcm-tokens/*`, `/mobile/cloudinary/signature`, `/mobile/videos` |

Roles, users admin, devices, plans, billing, integration partner and dashboard analytics are not in the Mobile spec and need a separate web or admin API spec.

## 8. Non-functional requirements

- **Real-time**: map and list updates within about 10 seconds. Reconnect SSE with a fresh token when it drops.
- **Security**: HTTPS only, short-lived access tokens with single-use refresh tokens, route guards, role-based UI and API permissions, no secrets in client code. Handle a refresh failure by returning to login without a loop.
- **Responsive and theming**: desktop first with a collapsible sidebar, usable on tablet, and light and dark themes.
- **Performance**: paginated lists, debounced search and virtualised map markers for large fleets.
- **Localisation**: English now. The mobile app already has translations, so plan for Hindi and Punjabi.
- **Resilience**: loading, empty and error states on every list. A 403 should show a "no permission" message, not an empty table.
- **Data handling**: tolerate partial or empty fields from the API (for example `endLocation: ""`).

## 9. Open items (need an admin account or screenshots)

1. Table columns, row actions and create/edit forms for Roles, Users, Devices, Vehicles, Drivers, Plans, Integration Partner and Assignments.
2. The permission matrix and the View Mode options.
3. The Alerts panel contents, the Filters dialog, the Download fleet data format, and the Profile and Update Password dialogs.
4. The report output tables and the export formats.
5. The billing flow (credits, plan purchase and payment gateway).
6. The web or admin API spec.
7. Which Dashboard widgets are real versus sample data.
