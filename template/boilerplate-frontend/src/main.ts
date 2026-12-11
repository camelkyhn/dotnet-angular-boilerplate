import { platformBrowser } from '@angular/platform-browser';
import { enableProdMode } from '@angular/core';
import { environment } from './environments/environment';
import { RootModule } from './root.module';
import { loadAppConfig } from '@shared/helpers/AppConfigHelper';

if (environment.production) {
    enableProdMode();
}

const bootstrap = () => {
    return loadAppConfig().then(() => platformBrowser().bootstrapModule(RootModule));
};

bootstrap().catch(error => console.error(error));
