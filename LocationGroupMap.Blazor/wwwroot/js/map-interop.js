window.mapModule = {
    maps: {},
    markers: {},
    meetingPointHandlers: {},

    initializeMap: function (elementId, lat, lng, zoom) {
        if (window.mapModule.maps[elementId]) {
            return;
        }

        const map = L.map(elementId).setView([lat, lng], zoom);
        L.tileLayer('https://{s}.tile.openstreetmap.org/{z}/{x}/{y}.png', {
            attribution: '© OpenStreetMap contributors',
            maxZoom: 19
        }).addTo(map);

        window.mapModule.maps[elementId] = map;
        window.mapModule.markers[elementId] = {};

        setTimeout(() => map.invalidateSize(), 100);

        return true;
    },

    updateMarkers: function (elementId, members, meetingPoint, currentMemberId) {
        const map = window.mapModule.maps[elementId];
        if (!map) return;

        const markers = window.mapModule.markers[elementId];

        // Remove old markers (but keep current-location)
        const currentLocationMarker = markers['current-location'];
        Object.values(markers).forEach(marker => {
            if (marker.marker) map.removeLayer(marker.marker);
            if (marker.circle) map.removeLayer(marker.circle);
        });
        window.mapModule.markers[elementId] = {};
        if (currentLocationMarker) {
            window.mapModule.markers[elementId]['current-location'] = currentLocationMarker;
        }

        const bounds = L.latLngBounds();
        let hasMarkers = false;
        let maxDistance = 0;
        let currentLocation = null;
        let membersWithLocation = 0;
        let otherMembersCount = 0;

        // Get current location from the current-location marker if available
        if (currentLocationMarker && currentLocationMarker.marker) {
            const latLng = currentLocationMarker.marker.getLatLng();
            currentLocation = [latLng.lat, latLng.lng];
        }

        // Add member markers
        members.forEach(member => {
            if (member.latitude !== null && member.latitude !== undefined && member.longitude !== null && member.longitude !== undefined) {
                const color = member.color || '#FF0000';
                const icon = L.divIcon({
                    html: `
                        <div style="
                            background-color: ${color};
                            border-radius: 50%;
                            width: 30px;
                            height: 30px;
                            display: flex;
                            align-items: center;
                            justify-content: center;
                            border: 2px solid white;
                            box-shadow: 0 2px 4px rgba(0,0,0,0.3);
                            font-weight: bold;
                            font-size: 12px;
                            color: white;
                        ">
                            ${member.displayName.substring(0, 1)}
                        </div>
                    `,
                    className: 'member-marker',
                    iconSize: [30, 30],
                    iconAnchor: [15, 15]
                });

                const marker = L.marker([member.latitude, member.longitude], { icon: icon })
                    .bindPopup(`
                        <div style="text-align: center;">
                            <strong>${member.displayName}</strong><br/>
                            ${member.isStale ? '<span style="color: red;">No recent updates</span>' : 'Tracking...'}
                        </div>
                    `)
                    .addTo(map);

                membersWithLocation++;

                // Calculate distance from current location if available
                if (currentLocation) {
                    const distance = window.mapModule.calculateDistance(
                        currentLocation[0], currentLocation[1],
                        member.latitude, member.longitude
                    );

                    const isCurrentMember = currentMemberId && member.id === currentMemberId;
                    if (!isCurrentMember) {
                        otherMembersCount++;
                        if (distance > maxDistance) {
                            maxDistance = distance;
                        }
                    }
                }

                // Add heading arrow if available
                if (member.heading !== null && member.heading !== undefined) {
                    const arrowIcon = L.divIcon({
                        html: `
                            <div style="transform: rotate(${member.heading}deg); font-size: 24px;">
                                ↑
                            </div>
                        `,
                        className: 'heading-arrow',
                        iconSize: [24, 24],
                        iconAnchor: [12, 12]
                    });

                    const arrowMarker = L.marker(
                        [member.latitude + 0.00015, member.longitude + 0.00015],
                        { icon: arrowIcon }
                    ).addTo(map);

                    window.mapModule.markers[elementId][`arrow-${member.id}`] = { marker: arrowMarker };
                }

                bounds.extend([member.latitude, member.longitude]);
                window.mapModule.markers[elementId][`member-${member.id}`] = { marker: marker };
                hasMarkers = true;
            }
        });

        let membersCircleBounds = null;
        let hasMeetingPointTarget = false;

        // Add meeting point
        if (meetingPoint && meetingPoint.latitude !== null && meetingPoint.latitude !== undefined && meetingPoint.longitude !== null && meetingPoint.longitude !== undefined) {
            const meetingIcon = L.divIcon({
                html: `
                    <div style="
                        background-color: #FFD700;
                        border-radius: 50%;
                        width: 40px;
                        height: 40px;
                        display: flex;
                        align-items: center;
                        justify-content: center;
                        border: 3px solid #FFA500;
                        box-shadow: 0 2px 8px rgba(0,0,0,0.4);
                        font-size: 20px;
                    ">
                        📍
                    </div>
                `,
                className: 'meeting-point-marker',
                iconSize: [40, 40],
                iconAnchor: [20, 20]
            });

            const meetingMarker = L.marker(
                [meetingPoint.latitude, meetingPoint.longitude],
                { icon: meetingIcon }
            ).addTo(map);

            if (currentLocation) {
                const meetingDistance = window.mapModule.calculateDistance(
                    currentLocation[0], currentLocation[1],
                    meetingPoint.latitude, meetingPoint.longitude
                );

                if (meetingDistance > 0) {
                    hasMeetingPointTarget = true;
                }

                if (meetingDistance > maxDistance) {
                    maxDistance = meetingDistance;
                }
            }

            bounds.extend([meetingPoint.latitude, meetingPoint.longitude]);
            window.mapModule.markers[elementId]['meeting-point'] = { marker: meetingMarker };
            hasMarkers = true;
        }

        const hasCircleTargets = otherMembersCount > 0 || hasMeetingPointTarget;

        // Add circle showing the furthest other member or meeting point
        if (currentLocation && hasCircleTargets && maxDistance > 0) {
            const radiusCircle = L.circle(currentLocation, {
                radius: maxDistance,
                color: '#4DA3FF',
                weight: 3,
                opacity: 0.7,
                fill: true,
                fillColor: '#8CC8FF',
                fillOpacity: 0.18
            }).addTo(map);

            // Keep the big distance circle behind markers.
            radiusCircle.bringToBack();

            window.mapModule.markers[elementId]['members-circle'] = { circle: radiusCircle };
            membersCircleBounds = radiusCircle.getBounds();
        }

        // Keep current user centered and zoom to include members/meeting point inside the blue radius circle.
        if (currentLocation) {
            const shouldUseCircleZoom = hasCircleTargets
                && membersCircleBounds
                && membersCircleBounds.isValid();

            if (shouldUseCircleZoom) {
                // Fit full circle in viewport so farthest target is always visible.
                const zoomForCircle = map.getBoundsZoom(membersCircleBounds, false, L.point(60, 60));
                map.setView(currentLocation, Math.min(19, zoomForCircle), { animate: false });
            } else {
                map.setView(currentLocation, map.getZoom(), { animate: false });
            }
            return;
        }

        // Fallback when current location is not available
        if (hasMarkers && bounds.isValid()) {
            map.fitBounds(bounds, { padding: [50, 50] });
        }
    },

    // Calculate distance between two points in meters (Haversine formula)
    calculateDistance: function (lat1, lon1, lat2, lon2) {
        const R = 6371000; // Earth's radius in meters
        const dLat = (lat2 - lat1) * Math.PI / 180;
        const dLon = (lon2 - lon1) * Math.PI / 180;
        const a = Math.sin(dLat / 2) * Math.sin(dLat / 2) +
                  Math.cos(lat1 * Math.PI / 180) * Math.cos(lat2 * Math.PI / 180) *
                  Math.sin(dLon / 2) * Math.sin(dLon / 2);
        const c = 2 * Math.atan2(Math.sqrt(a), Math.sqrt(1 - a));
        return R * c;
    },

    getCurrentLocation: function () {
        return new Promise((resolve, reject) => {
            if (!navigator.geolocation) {
                reject('Geolocation not supported');
            }

            navigator.geolocation.getCurrentPosition(
                (position) => {
                    resolve({
                        latitude: position.coords.latitude,
                        longitude: position.coords.longitude,
                        accuracy: position.coords.accuracy,
                        speed: position.coords.speed,
                        course: position.coords.heading
                    });
                },
                (error) => {
                    reject(error.message);
                }
            );
        });
    },

    watchLocation: function (dotNetRef, options) {
        if (!navigator.geolocation) {
            throw new Error('Geolocation not supported');
        }

        const watchOptions = {
            enableHighAccuracy: options?.enableHighAccuracy ?? true,
            timeout: options?.timeout ?? 5000,
            maximumAge: options?.maximumAge ?? 0
        };

        return navigator.geolocation.watchPosition(
            (position) => {
                if (dotNetRef) {
                    dotNetRef.invokeMethodAsync('HandleLocationUpdate', {
                        latitude: position.coords.latitude,
                        longitude: position.coords.longitude,
                        accuracy: position.coords.accuracy,
                        speed: position.coords.speed,
                        course: position.coords.heading
                    });
                }
            },
            (error) => {
                console.error('Geolocation error:', error);
            },
            watchOptions
        );
    },

    stopWatchingLocation: function (watchId) {
        if (watchId) {
            navigator.geolocation.clearWatch(watchId);
        }
    },

    enableMeetingPointSelection: function (elementId, dotNetRef) {
        const map = window.mapModule.maps[elementId];
        if (!map) return false;

        window.mapModule.disableMeetingPointSelection(elementId);

        const container = map.getContainer();
        if (container) {
            container.style.cursor = 'crosshair';
        }

        const handler = function (e) {
            window.mapModule.disableMeetingPointSelection(elementId);

            if (dotNetRef) {
                dotNetRef.invokeMethodAsync('HandleMeetingPointSelected', {
                    latitude: e.latlng.lat,
                    longitude: e.latlng.lng
                });
            }
        };

        map.on('click', handler);
        window.mapModule.meetingPointHandlers[elementId] = handler;
        return true;
    },

    disableMeetingPointSelection: function (elementId) {
        const map = window.mapModule.maps[elementId];
        if (!map) return;

        const handler = window.mapModule.meetingPointHandlers[elementId];
        if (handler) {
            map.off('click', handler);
            delete window.mapModule.meetingPointHandlers[elementId];
        }

        const container = map.getContainer();
        if (container) {
            container.style.cursor = '';
        }
    },

    blinkMeetingPoint: function (elementId, durationMs) {
        const mapMarkers = window.mapModule.markers[elementId];
        if (!mapMarkers || !mapMarkers['meeting-point'] || !mapMarkers['meeting-point'].marker) {
            return false;
        }

        const markerEntry = mapMarkers['meeting-point'];
        const marker = markerEntry.marker;

        if (markerEntry.blinkIntervalId) {
            clearInterval(markerEntry.blinkIntervalId);
            markerEntry.blinkIntervalId = null;
        }

        if (markerEntry.blinkTimeoutId) {
            clearTimeout(markerEntry.blinkTimeoutId);
            markerEntry.blinkTimeoutId = null;
        }

        marker.setOpacity(1);

        let isDimmed = false;
        markerEntry.blinkIntervalId = setInterval(() => {
            isDimmed = !isDimmed;
            marker.setOpacity(isDimmed ? 0.2 : 1);
        }, 170);

        markerEntry.blinkTimeoutId = setTimeout(() => {
            if (markerEntry.blinkIntervalId) {
                clearInterval(markerEntry.blinkIntervalId);
                markerEntry.blinkIntervalId = null;
            }
            markerEntry.blinkTimeoutId = null;
            marker.setOpacity(1);
        }, durationMs ?? 1800);

        return true;
    },

    showCurrentLocation: function (elementId, lat, lng, accuracy) {
        return new Promise((resolve) => {
            setTimeout(() => {
                const map = window.mapModule.maps[elementId];
                if (!map) {
                    console.error('Map not found for element:', elementId);
                    resolve(false);
                    return;
                }

                // Remove old current location marker if exists
                if (window.mapModule.markers[elementId] && window.mapModule.markers[elementId]['current-location']) {
                    map.removeLayer(window.mapModule.markers[elementId]['current-location'].marker);
                    if (window.mapModule.markers[elementId]['current-location'].circle) {
                        map.removeLayer(window.mapModule.markers[elementId]['current-location'].circle);
                    }
                }

                // Add current location marker (blue dot with white border)
                const currentLocationIcon = L.divIcon({
                    html: `
                        <div style="
                            background-color: #4285F4;
                            border-radius: 50%;
                            width: 20px;
                            height: 20px;
                            display: flex;
                            align-items: center;
                            justify-content: center;
                            border: 3px solid white;
                            box-shadow: 0 0 0 2px #4285F4, 0 2px 6px rgba(0,0,0,0.3);
                        "></div>
                    `,
                    className: 'current-location-marker',
                    iconSize: [20, 20],
                    iconAnchor: [10, 10]
                });

                const marker = L.marker([lat, lng], { icon: currentLocationIcon })
                    .bindPopup('📍 You are here')
                    .addTo(map);

                if (!window.mapModule.markers[elementId]) {
                    window.mapModule.markers[elementId] = {};
                }

                window.mapModule.markers[elementId]['current-location'] = {
                    marker: marker
                };

                map.setView([lat, lng], map.getZoom(), { animate: false });

                console.log('Current location marker added at:', lat, lng);
                resolve(true);
            }, 200);
        });
    }
};
