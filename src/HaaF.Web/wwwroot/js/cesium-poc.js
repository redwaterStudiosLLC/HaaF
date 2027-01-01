let viewer;
let dotNetRef;
let selectionHandler;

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
    initializeSelection();
}

export function setEvents(events) {
    if (!viewer) return { renderedGeometryCount: 0, unsupportedGeometryCount: 0, noGeometryEventCount: 0 };

    viewer.entities.removeAll();
    let renderedGeometryCount = 0;
    let unsupportedGeometryCount = 0;
    let noGeometryEventCount = 0;

    for (const event of events ?? []) {
        if (!event.locations?.length) {
            noGeometryEventCount++;
            continue;
        }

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

    if (renderedGeometryCount > 0) viewer.flyTo(viewer.entities, { duration: 1.25 });
    return { renderedGeometryCount, unsupportedGeometryCount, noGeometryEventCount };
}

function addGeometry(event, location, geoJson) {
    const properties = { eventId: event.eventId, locationId: location.locationId ?? null };
    const type = geoJson.type;

    if (type === "Point") {
        const coordinates = geoJson.coordinates;
        if (!validCoordinate(coordinates)) return false;
        viewer.entities.add({
            position: Cesium.Cartesian3.fromDegrees(coordinates[0], coordinates[1]),
            point: { pixelSize: 9, color: Cesium.Color.GOLD, outlineColor: Cesium.Color.WHITE, outlineWidth: 1 },
            label: { text: event.name, font: "14px sans-serif", pixelOffset: new Cesium.Cartesian2(10, -10) },
            properties
        });
        addUncertainty(event, location, coordinates);
        return true;
    }

    if (type === "Polygon") {
        const hierarchy = polygonHierarchy(geoJson.coordinates);
        if (!hierarchy) return false;
        viewer.entities.add({
            polygon: { hierarchy, material: Cesium.Color.GOLD.withAlpha(0.35), outline: true, outlineColor: Cesium.Color.WHITE },
            label: { text: event.name, font: "14px sans-serif", pixelOffset: new Cesium.Cartesian2(10, -10) },
            properties
        });
        return true;
    }

    if (type === "MultiPoint") {
        const coordinatesList = geoJson.coordinates;
        if (!Array.isArray(coordinatesList) || coordinatesList.length === 0 || !coordinatesList.every(validCoordinate)) return false;
        for (const coordinates of coordinatesList) {
            viewer.entities.add({
                position: Cesium.Cartesian3.fromDegrees(coordinates[0], coordinates[1]),
                point: { pixelSize: 8, color: Cesium.Color.GOLD, outlineColor: Cesium.Color.WHITE, outlineWidth: 1 },
                properties
            });
            addUncertainty(event, location, coordinates);
        }
        return true;
    }

    if (type === "MultiPolygon") {
        const polygons = geoJson.coordinates;
        if (!Array.isArray(polygons) || polygons.length === 0) return false;
        const hierarchies = polygons.map(polygonHierarchy);
        if (hierarchies.some(hierarchy => !hierarchy)) return false;
        for (const hierarchy of hierarchies) {
            viewer.entities.add({
                polygon: { hierarchy, material: Cesium.Color.GOLD.withAlpha(0.35), outline: true, outlineColor: Cesium.Color.WHITE },
                properties
            });
        }
        return true;
    }

    return false;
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
    viewer.entities.add({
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
    if (viewer) {
        viewer.destroy();
        viewer = null;
    }
    dotNetRef = null;
}

export function initializeSelection() {
    if (!viewer) return;
    selectionHandler = new Cesium.ScreenSpaceEventHandler(viewer.scene.canvas);
    selectionHandler.setInputAction(async movement => {
        const picked = viewer.scene.pick(movement.position);
        const eventId = picked?.id?.properties?.eventId?.getValue();
        if (eventId && dotNetRef) await dotNetRef.invokeMethodAsync("SelectEventAsync", eventId);
    }, Cesium.ScreenSpaceEventType.LEFT_CLICK);
}
