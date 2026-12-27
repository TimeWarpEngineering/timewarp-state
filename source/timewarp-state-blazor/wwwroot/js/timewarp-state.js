import { JsonRequestHandlerMethodName } from './constants.js';
export class TimeWarpState {
    async DispatchRequest(requestTypeFullName, request) {
        if (!this.jsonRequestHandler) {
            throw new Error('jsonRequestHandler is not initialized. Add <TimeWarpJavaScriptInterop /> and wait for its first interactive render to finish.');
        }
        const requestAsJson = JSON.stringify(request);
        await this.jsonRequestHandler.invokeMethodAsync(JsonRequestHandlerMethodName, requestTypeFullName, requestAsJson);
    }
}
export const timeWarpState = new TimeWarpState();
//# sourceMappingURL=timewarp-state.js.map