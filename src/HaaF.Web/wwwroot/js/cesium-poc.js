let viewer;
let dotNetRef;
let selectionHandler;
let eventDataSource;
let hoverTooltip;
let selectedEventId;
let clusterCycleKey;
let clusterCycleIndex = 0;
const eventMarkersById = new Map();
const eventNamesById = new Map();

export function createViewer(elementId, dotNetObject) {
    dotNetRef = dotNetObject;
    Cesium.Ion.defaultAccessToken = "";

    const satelliteImagery = new Cesium.UrlTemplateImageryProvider({
        url: "https://services.arcgisonline.com/ArcGIS/rest/services/World_Imagery/MapServer/tile/{z}/{y}/{x}",
        credit: "Imagery © Esri, Maxar, Earthstar Geographics, and the GIS User Community"
    });

    viewer = new Cesium.Viewer(elementId, {
        baseLayer: new Cesium.ImageryLayer(satelliteImagery),
        baseLayerPicker: false,
        geocoder: false,
        sceneModePicker: false,
        homeButton: true,
        navigationHelpButton: false,
        animation: false,
        timeline: false,
        infoBox: false,
        selectionIndicator: false,
        shouldAnimate: false,
        terrainProvider: new Cesium.EllipsoidTerrainProvider()
    });

    viewer.scene.globe.enableLighting = false;
    viewer.resolutionScale = 1;

    eventDataSource = new Cesium.CustomDataSource("HaaF Events");
    eventDataSource.clustering.enabled = true;
    eventDataSource.clustering.pixelRange = 48;
    eventDataSource.clustering.minimumClusterSize = 2;
    eventDataSource.clustering.clusterEvent.addEventListener((entities, cluster) => {
        const eventIds = getUniqueEventIds(entities);
        cluster.billboard.show = false;
        cluster.point.show = false;
        cluster.label.show = true;
        cluster.label.text = eventIds.length.toLocaleString();
        cluster.label.font = "bold 14px sans-serif";
        cluster.label.fillColor = Cesium.Color.WHITE;
        cluster.label.outlineColor = Cesium.Color.BLACK;
        cluster.label.outlineWidth = 3;
        cluster.label.showBackground = true;
        cluster.label.backgroundColor = Cesium.Color.fromCssColorString("#242424").withAlpha(0.9);
        cluster.label.backgroundPadding = new Cesium.Cartesian2(8, 5);
    });
    viewer.dataSources.add(eventDataSource);

    hoverTooltip = document.createElement("div");
    Object.assign(hoverTooltip.style, {
        position: "absolute",
        display: "none",
        zIndex: "10",
        pointerEvents: "none",
        maxWidth: "320px",
        padding: "6px 9px",
        borderRadius: "4px",
        color: "white",
        background: "rgba(20, 25, 30, 0.94)",
        border: "1px solid rgba(255, 255, 255, 0.25)",
        font: "13px sans-serif"
    });
    viewer.container.appendChild(hoverTooltip);

    initializeSelection();
}

export function setEvents(events) {
    if (!viewer || !eventDataSource) return { renderedGeometryCount: 0, unsupportedGeometryCount: 0, noGeometryEventCount: 0 };

    eventDataSource.entities.removeAll();
    eventMarkersById.clear();
    eventNamesById.clear();
    selectedEventId = undefined;
    clusterCycleKey = undefined;
    hoverTooltip.style.display = "none";
    let renderedGeometryCount = 0;
    let unsupportedGeometryCount = 0;
    let noGeometryEventCount = 0;

    for (const event of events ?? []) {
        if (!event.locations?.length) {
            noGeometryEventCount++;
            continue;
        }

        eventNamesById.set(String(event.eventId), event.name ?? "Untitled Event");
        for (const location of event.locations) {
            if (!location.geoJson) {
                unsupportedGeometryCount++;
                continue;
            }

            let geoJson;
            try {
                geoJson = typeof location.geoJson === "string" ? JSON.parse(location.geoJson) : location.geoJson;
            } catch {
                unsupportedGeometryCount++;
                continue;
            }

            if (addGeometry(event, location, geoJson)) renderedGeometryCount++;
            else unsupportedGeometryCount++;
        }
    }

    if (renderedGeometryCount > 0) viewer.flyTo(eventDataSource, { duration: 1.25 });
    return { renderedGeometryCount, unsupportedGeometryCount, noGeometryEventCount };
}

function addGeometry(event, location, geoJson) {
    const properties = { eventId: event.eventId, locationId: location.locationId ?? null };
    const type = geoJson.type;

    if (type === "Point") {
        const coordinates = geoJson.coordinates;
        if (!validCoordinate(coordinates)) return false;
        addEventMarker(event, location, coordinates);
        addUncertainty(event, location, coordinates);
        return true;
    }

    if (type === "Polygon") {
        const hierarchy = polygonHierarchy(geoJson.coordinates);
        const anchor = polygonAnchor(geoJson.coordinates?.[0]);
        if (!hierarchy || !anchor) return false;
        eventDataSource.entities.add({
            polygon: { hierarchy, material: Cesium.Color.GOLD.withAlpha(0.35), outline: true, outlineColor: Cesium.Color.WHITE },
            properties
        });
        addEventMarker(event, location, anchor);
        return true;
    }

    if (type === "MultiPoint") {
        const coordinatesList = geoJson.coordinates;
        if (!Array.isArray(coordinatesList) || coordinatesList.length === 0 || !coordinatesList.every(validCoordinate)) return false;
        for (const coordinates of coordinatesList) {
            addEventMarker(event, location, coordinates, 8);
            addUncertainty(event, location, coordinates);
        }
        return true;
    }

    if (type === "MultiPolygon") {
        const polygons = geoJson.coordinates;
        if (!Array.isArray(polygons) || polygons.length === 0) return false;
        const hierarchies = polygons.map(polygonHierarchy);
        const anchors = polygons.map(polygon => polygonAnchor(polygon?.[0]));
        if (hierarchies.some(hierarchy => !hierarchy) || anchors.some(anchor => !anchor)) return false;
        for (let index = 0; index < hierarchies.length; index++) {
            eventDataSource.entities.add({
                polygon: { hierarchy: hierarchies[index], material: Cesium.Color.GOLD.withAlpha(0.35), outline: true, outlineColor: Cesium.Color.WHITE },
                properties
            });
            addEventMarker(event, location, anchors[index]);
        }
        return true;
    }

    return false;
}

function addEventMarker(event, location, coordinates, pixelSize = 9) {
    const eventId = String(event.eventId);
    const marker = eventDataSource.entities.add({
        position: Cesium.Cartesian3.fromDegrees(coordinates[0], coordinates[1]),
        point: { pixelSize, color: Cesium.Color.GOLD, outlineColor: Cesium.Color.WHITE, outlineWidth: 1 },
        properties: { eventId: event.eventId, locationId: location.locationId ?? null }
    });
    const markers = eventMarkersById.get(eventId) ?? [];
    markers.push({ entity: marker, pixelSize });
    eventMarkersById.set(eventId, markers);
}

function polygonAnchor(ring) {
    if (!Array.isArray(ring) || ring.length < 4 || !ring.every(validCoordinate)) return null;
    const first = ring[0];
    const last = ring[ring.length - 1];
    const isClosed = first[0] === last[0] && first[1] === last[1];
    const openRing = isClosed ? ring.slice(0, -1) : ring;
    let longitudeX = 0;
    let longitudeY = 0;
    let latitude = 0;
    for (const coordinate of openRing) {
        const radians = Cesium.Math.toRadians(coordinate[0]);
        longitudeX += Math.cos(radians);
        longitudeY += Math.sin(radians);
        latitude += coordinate[1];
    }
    const longitude = Cesium.Math.toDegrees(Math.atan2(longitudeY, longitudeX));
    return [longitude, latitude / openRing.length];
}

function getEventId(entity) {
    const value = entity?.properties?.eventId?.getValue?.(Cesium.JulianDate.now());
    return value == null ? null : String(value);
}

function getUniqueEventIds(entities) {
    return [...new Set(entities.map(getEventId).filter(Boolean))];
}

function polygonHierarchy(rings) {
    if (!Array.isArray(rings) || rings.length === 0) return null;
    const positions = ringPositions(rings[0]);
    if (!positions) return null;
    const holes = [];
    for (const ring of rings.slice(1)) {
        const holePositions = ringPositions(ring);
        if (!holePositions) return null;
        holes.push(new Cesium.PolygonHierarchy(holePositions));
    }
    return new Cesium.PolygonHierarchy(positions, holes);
}

function ringPositions(ring) {
    if (!Array.isArray(ring) || ring.length < 4 || !ring.every(validCoordinate)) return null;
    const degrees = ring.map(coordinate => [coordinate[0], coordinate[1]]).flat();
    return Cesium.Cartesian3.fromDegreesArray(degrees);
}

function validCoordinate(coordinate) {
    return Array.isArray(coordinate) && coordinate.length >= 2 &&
        Number.isFinite(coordinate[0]) && Number.isFinite(coordinate[1]) &&
        coordinate[0] >= -180 && coordinate[0] <= 180 &&
        coordinate[1] >= -90 && coordinate[1] <= 90;
}

function addUncertainty(event, location, coordinates) {
    if (!location.uncertaintyRadiusMeters || location.uncertaintyRadiusMeters <= 0) return;
    eventDataSource.entities.add({
        position: Cesium.Cartesian3.fromDegrees(coordinates[0], coordinates[1]),
        ellipse: {
            semiMajorAxis: location.uncertaintyRadiusMeters,
            semiMinorAxis: location.uncertaintyRadiusMeters,
            material: Cesium.Color.CYAN.withAlpha(0.18),
            outline: true,
            outlineColor: Cesium.Color.CYAN.withAlpha(0.5)
        },
        properties: { eventId: event.eventId, locationId: location.locationId ?? null }
    });
}

export function disposeViewer() {
    selectionHandler?.destroy();
    selectionHandler = null;
    hoverTooltip?.remove();
    hoverTooltip = null;
    if (viewer) {
        viewer.destroy();
        viewer = null;
    }
    eventDataSource = null;
    eventMarkersById.clear();
    eventNamesById.clear();
    selectedEventId = undefined;
    clusterCycleKey = undefined;
    dotNetRef = null;
}

export function initializeSelection() {
    if (!viewer) return;
    selectionHandler?.destroy();
    selectionHandler = new Cesium.ScreenSpaceEventHandler(viewer.scene.canvas);
    selectionHandler.setInputAction(async movement => {
        const pickedId = viewer.scene.pick(movement.position)?.id;
        const eventIds = Array.isArray(pickedId) ? getUniqueEventIds(pickedId) : [getEventId(pickedId)].filter(Boolean);
        if (eventIds.length === 0 || !dotNetRef) return;

        let eventId = eventIds[0];
        if (Array.isArray(pickedId) && eventIds.length > 1) {
            const signature = [...eventIds].sort().join("|");
            clusterCycleIndex = signature === clusterCycleKey ? (clusterCycleIndex + 1) % eventIds.length : 0;
            clusterCycleKey = signature;
            eventId = [...eventIds].sort()[clusterCycleIndex];
        } else {
            clusterCycleKey = undefined;
        }

        if (selectedEventId) {
            for (const marker of eventMarkersById.get(selectedEventId) ?? []) {
                marker.entity.point.color = Cesium.Color.GOLD;
                marker.entity.point.pixelSize = marker.pixelSize;
            }
        }
        selectedEventId = eventId;
        for (const marker of eventMarkersById.get(eventId) ?? []) {
            marker.entity.point.color = Cesium.Color.CYAN;
            marker.entity.point.pixelSize = 13;
        }
        await dotNetRef.invokeMethodAsync("SelectEventAsync", eventId);
    }, Cesium.ScreenSpaceEventType.LEFT_CLICK);

    selectionHandler.setInputAction(movement => {
        const pickedId = viewer.scene.pick(movement.endPosition)?.id;
        const eventIds = Array.isArray(pickedId) ? getUniqueEventIds(pickedId) : [getEventId(pickedId)].filter(Boolean);
        const canvasRect = viewer.scene.canvas.getBoundingClientRect();
        const containerRect = viewer.container.getBoundingClientRect();
        const isCluster = Array.isArray(pickedId);
        if (eventIds.length === 0) {
            hoverTooltip.style.display = "none";
            viewer.container.style.cursor = "";
            return;
        }

        hoverTooltip.textContent = isCluster && eventIds.length > 1
            ? `${eventIds.length} Events — click to inspect each`
            : eventNamesById.get(eventIds[0]) ?? "Event";
        hoverTooltip.style.left = `${canvasRect.left - containerRect.left + movement.endPosition.x + 12}px`;
        hoverTooltip.style.top = `${canvasRect.top - containerRect.top + movement.endPosition.y + 12}px`;
        hoverTooltip.style.display = "block";
        viewer.container.style.cursor = "pointer";
    }, Cesium.ScreenSpaceEventType.MOUSE_MOVE);
}
