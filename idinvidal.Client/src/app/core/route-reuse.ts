import { ActivatedRouteSnapshot, BaseRouteReuseStrategy } from '@angular/router';

/** 從一個專案切換到另一個專案時重新建立頁面，否則會停留在原本的內容。 */
export class ReloadOnParamChange extends BaseRouteReuseStrategy {
  override shouldReuseRoute(future: ActivatedRouteSnapshot, current: ActivatedRouteSnapshot): boolean {
    return (
      super.shouldReuseRoute(future, current) && future.paramMap.get('slug') === current.paramMap.get('slug')
    );
  }
}
