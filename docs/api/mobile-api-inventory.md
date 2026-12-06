# TrakX Mobile API inventory

Generated from `https://api.trakxgps.com/v3/api-docs/Mobile` (OpenAPI 3.1.0, "Fleet Management API") on 2026-12-06.
This is the **compatibility baseline**: routes, methods, payload shapes and the SSE stream must be preserved. The spec is not a complete description; real Flutter client usage is also authoritative (not yet inspected).

38 paths, 97 schemas. Security scheme: `bearerAuth` (JWT). Login sets JWT and refresh-token **cookies**.

Responses are wrapped as `ApiResponse<T>` (`ApiResponseXxx` schemas) except the SSE stream.

## Geofence Management

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| GET | `/mobile/geofences/{geofenceId}` | Get geofence | geofenceId(path) | - | ApiResponseGeofenceDetailResponse | */* | 200 |
| PUT | `/mobile/geofences/{geofenceId}` | Update geofence | geofenceId(path) | GeofenceRequestDto | ApiResponseObject | */* | 200 |
| DELETE | `/mobile/geofences/{geofenceId}` | Delete geofence | geofenceId(path) | - | ApiResponseObject | */* | 200 |
| GET | `/mobile/geofences` | List geofences | - | - | ApiResponseListGeofenceListResponse | */* | 200 |
| POST | `/mobile/geofences` | Create geofence | - | GeofenceRequestDto | ApiResponseUUID | */* | 200 |
| PATCH | `/mobile/geofences/{geofenceId}/toggle-active` | Toggle active | geofenceId(path) | VehicleGeofenceActiveDto | ApiResponseObject | */* | 200 |

## Driver Management

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| GET | `/mobile/drivers/{driverId}` | Get driver by ID | driverId(path) | - | ApiResponseDriverResponse | */* | 200 |
| PUT | `/mobile/drivers/{driverId}` | Update driver | driverId(path) | DriverRequest | ApiResponseDriverResponse | */* | 200 |
| POST | `/mobile/drivers` | Create driver | - | DriverRequest | ApiResponseDriverResponse | */* | 200 |
| POST | `/mobile/drivers/search` | List drivers | - | PaginationListRequest | ApiResponseListDriverResponse | */* | 200 |
| DELETE | `/mobile/drivers/{driverId}/hard` | Permanently delete driver | driverId(path) | - | ApiResponseObject | */* | 200 |

## Vehicle Management

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| POST | `/mobile/vehicles/{vehicleId}/gps-certificates/preview` | Generate preview GPS certificate | vehicleId(path) | CertificateRequestDto | string | text/html | 200 |
| POST | `/mobile/vehicles/{vehicleId}/driver` | Assign driver to vehicle | vehicleId(path) | DriverAssignmentRequest | ApiResponseObject | */* | 200 |
| DELETE | `/mobile/vehicles/{vehicleId}/driver` | Unassign driver from vehicle | vehicleId(path) | - | ApiResponseObject | */* | 200 |
| POST | `/mobile/vehicles/snapshot` | Snapshot vehicles | - | VehicleMobileSnapshotRequest | ApiResponseMobileVehicleLiveResponseDto | */* | 200 |
| POST | `/mobile/vehicles/my-live` | List vehicles | - | PaginationListRequest | ApiResponseMobileVehicleLiveResponseDto | */* | 200 |
| POST | `/mobile/vehicles/live-map` | Live map | - | LiveMapRequest | ApiResponseListMapVehicleDto | */* | 200 |
| PATCH | `/mobile/vehicles/{vehicleId}/parking-alarm` | Update parking alarm | vehicleId(path) | ParkingAlarmRequest | ApiResponseObject | */* | 200 |
| PATCH | `/mobile/vehicles/{vehicleId}/mileage` | Update vehicle mileage | vehicleId(path) | VehicleMileageRequest | ApiResponseObject | */* | 200 |
| PATCH | `/mobile/vehicles/alert-settings` | Update alert settings | - | VehicleAlertSettingsRequest | ApiResponseObject | */* | 200 |
| GET | `/mobile/vehicles/{vehicleId}/trips` | Get vehicle trip history | vehicleId(path), request(query) | - | ApiResponseVehicleTripResponseDto | */* | 200 |
| GET | `/mobile/vehicles/{vehicleId}/gps-details` | Get vehicle GPS details | vehicleId(path) | - | ApiResponseVehicleGpsDetailsResponseDto | */* | 200 |
| GET | `/mobile/vehicles/{vehicleId}/alert-settings` | Get alert settings | vehicleId(path) | - | ApiResponseVehicleAlertSettingsResponse | */* | 200 |
| GET | `/mobile/vehicles/my` | Get my vehicles | - | - | ApiResponseUserVehicleResponseDto | */* | 200 |

## Reports

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| POST | `/mobile/reports/{reportType}` | Generate report | reportType(path) | VehicleReportRequest | ApiResponseReportResponse | */* | 200 |

## Device FCM Management

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| POST | `/mobile/fcm-tokens/register` | Register or update FCM token | - | DeviceTokenRequest | ApiResponseString | */* | 200 |
| DELETE | `/mobile/fcm-tokens/unregister` | Unregister / Delete device FCM token | - | DeviceTokenRequest | ApiResponseString | */* | 200 |

## Auth Management

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| POST | `/mobile/auth/refresh` | Refresh access token | - | - | ApiResponseAuthResponse | */* | 200 |
| POST | `/mobile/auth/logout` | Logout | - | - | ApiResponseAuthResponse | */* | 200 |
| POST | `/mobile/auth/login` | User Login | - | LoginRequest | ApiResponseAuthResponse | */* | 200 |

## User Management

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| PATCH | `/mobile/users/reset-password` | Reset password for current user | - | UserResetPassword | ApiResponseObject | */* | 200 |
| GET | `/mobile/users/profile` | Get user profile | - | - | ApiResponseMobileUserProfileResponse | */* | 200 |
| PATCH | `/mobile/users/profile` | Update user profile | - | MobileUserProfileRequest | ApiResponseObject | */* | 200 |
| GET | `/mobile/users/notifications/mute` | Get user mute notifications | - | - | ApiResponseUserMuteNotificationDto | */* | 200 |
| PATCH | `/mobile/users/notifications/mute` | Mute notifications for current user | - | UserMuteNotificationDto | ApiResponseObject | */* | 200 |
| GET | `/mobile/users/subscriptions` | Get user subscriptions | - | - | ApiResponseUserSubscriptionResponseDto | */* | 200 |

## Vehicle Commands

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| PATCH | `/mobile/command/{vehicleId}/engine-lock` | Trigger engine lock/unlock | vehicleId(path) | EngineLockRequest | ApiResponseObject | */* | 200 |

## SSE

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| GET | `/stream/telemetry/{vehicleId}` | Real-time Telemetry Stream (SSE) | vehicleId(path) | - | array<ServerSentEventTelemetryStreamResponse> | text/event-stream | 200 |

## YouTube Video Viewer

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| GET | `/mobile/videos` | Get all YouTube Videos | - | - | ApiResponseListYouTubeVideoResponse | */* | 200 |

## System Types

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| GET | `/mobile/types/report-types` | Get all report types | - | - | ApiResponseListReportTypeResponse | */* | 200 |
| GET | `/mobile/types/geofence-types` | Get all geofence types | - | - | ApiResponseListGeofenceTypeResponse | */* | 200 |
| GET | `/mobile/types/geofence-location-types` | Get all geofence location types | - | - | ApiResponseListGeofenceLocationTypeResponse | */* | 200 |
| GET | `/mobile/types/alert-types` | Get all alert types | - | - | ApiResponseListAlertTypeResponse | */* | 200 |
| GET | `/mobile/types/address-types` | Get all address types | - | - | ApiResponseListAddressTypeResponse | */* | 200 |

## Cloudinary Management

| Method | Path | Summary | Params | Request body | Success response | Content type | Status codes |
|---|---|---|---|---|---|---|---|
| GET | `/mobile/cloudinary/signature` |  | - | - | object | */* | 200 |
